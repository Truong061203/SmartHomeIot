using System.IO;
using System.Runtime.InteropServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenCvSharp;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Vision;

namespace SmartHome.Services.Data;

// Anh luu o data/faces/<ten dang nhap>/01.jpg..03.jpg, embedding luu trong bang khuon_mat.
// Doc / ghi file qua ImDecode / ImEncode de duong dan co dau tieng Viet van chay.
public sealed class KhuonMatService(
    IDbContextFactory<SmartHomeDbContext> dbFactory,
    IConfiguration cauHinh,
    IPhatHienMatService phatHien,
    IEmbeddingService embedding,
    IOptions<CauHinhNhanDien> nhanDien,
    ILogger<KhuonMatService> logger) : IKhuonMatService
{
    // Anh tu dien thoai rat lon; thu nho truoc khi tim mat va luu
    private const int CanhLonToiDa = 1280;

    // Thay ca cum mot lan de thread nhan dien khong doc phai nua cu nua moi
    private sealed record BoMau(IReadOnlyList<MauKhuonMat> TatCa, IReadOnlyList<MauKhuonMat> HoatDong,
        IReadOnlyDictionary<int, MauKhuonMat> Trung);

    private BoMau _boMau = new([], [], new Dictionary<int, MauKhuonMat>());

    public KetQuaSoKhop ChonNguoi(float[] embedding)
    {
        var bo = Volatile.Read(ref _boMau);
        return SoKhop.ChonNguoi(embedding, bo.HoatDong, bo.Trung, nhanDien.Value);
    }

    public IReadOnlyDictionary<int, MauKhuonMat> CacNguoiTrung => Volatile.Read(ref _boMau).Trung;

    public MauKhuonMat? TimTrung(float[] embedding, int boQuaId) =>
        SoKhop.TimTrung(embedding, Volatile.Read(ref _boMau).TatCa, boQuaId, nhanDien.Value.NguongChanTrung);

    public string? DuongDanAnhDaiDien(string tenDangNhap)
    {
        string file = Path.Combine(ThuMucDuLieu.Lay(cauHinh), "faces", tenDangNhap, "01.jpg");
        return File.Exists(file) ? file : null;
    }

    public async Task NapMauAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var dong = await db.KhuonMat
            .Join(db.NguoiDung, k => k.NguoiDungId, n => n.Id,
                (k, n) => new { n.Id, n.TenDangNhap, n.HoTen, n.DuocMoCua, n.DangHoatDong, k.Embedding })
            .ToListAsync();
        var tatCa = dong
            .Select(d => (d.DangHoatDong, Mau: new MauKhuonMat(d.Id, d.TenDangNhap, d.DuocMoCua,
                MemoryMarshal.Cast<byte, float>(d.Embedding).ToArray(), d.HoTen)))
            .ToList();
        var hoatDong = tatCa.Where(x => x.DangHoatDong).Select(x => x.Mau).ToList();
        var trung = SoKhop.TimCacNguoiTrung(hoatDong, nhanDien.Value.NguongChanTrung);
        var dungDuoc = hoatDong.Where(m => !trung.ContainsKey(m.NguoiDungId)).ToList();
        var cu = Interlocked.Exchange(ref _boMau, new BoMau(tatCa.Select(x => x.Mau).ToList(), hoatDong, trung));
        GhiLogTrung(cu.Trung, trung);
        logger.LogInformation("Đã nạp {SoMau} mẫu khuôn mặt của {SoNguoi} thành viên", dungDuoc.Count,
            dungDuoc.Select(m => m.NguoiDungId).Distinct().Count());
    }

    // Nap lai rat nhieu lan, chi ghi log khi cap trung thay doi
    private void GhiLogTrung(IReadOnlyDictionary<int, MauKhuonMat> cu, IReadOnlyDictionary<int, MauKhuonMat> moi)
    {
        foreach (var (id, voi) in moi)
        {
            if (cu.TryGetValue(id, out var truoc) && truoc.NguoiDungId == voi.NguoiDungId) continue;
            logger.LogWarning("Ngừng nhận diện thành viên {Id} vì trùng mặt với {TenDangNhap}, cần đăng ký lại ảnh",
                id, voi.TenDangNhap);
        }
        foreach (int id in cu.Keys.Where(id => !moi.ContainsKey(id)))
            logger.LogInformation("Thành viên {Id} không còn trùng mặt với ai", id);
    }

    public KetQuaChupMat KiemTra(KhungHinh khung)
    {
        if (!phatHien.SanSang || !embedding.SanSang) return new(KiemTraAnhMat.ChuaCoModel, null);

        var (ketQua, mat) = ChonMatDangKy.Xet(phatHien.Tim(khung), nhanDien.Value.MatNhoNhatPx);
        if (ketQua != KiemTraAnhMat.Dat) return new(ketQua, null);

        var vector = embedding.Lay(khung, mat!);
        if (vector is null) return new(KiemTraAnhMat.ChuaCoModel, null);
        return new(KiemTraAnhMat.Dat, new AnhMatDangKy(khung, mat!, vector));
    }

    public KhungHinh? DocFile(string duongDan)
    {
        byte[] du = File.ReadAllBytes(duongDan);
        using var goc = Cv2.ImDecode(du, ImreadModes.Color);
        if (goc.Empty()) return null;

        double tiLe = Math.Min(1.0, (double)CanhLonToiDa / Math.Max(goc.Width, goc.Height));
        using var anh = tiLe < 1.0 ? goc.Resize(new Size(), tiLe, tiLe, InterpolationFlags.Area) : goc.Clone();
        var bgr = new byte[anh.Width * anh.Height * 3];
        Marshal.Copy(anh.Data, bgr, 0, bgr.Length);
        return new KhungHinh(bgr, anh.Width, anh.Height);
    }

    public async Task LuuAsync(int nguoiDungId, string tenDangNhap, IReadOnlyList<AnhMatDangKy> cacAnh)
    {
        string thuMucGoc = ThuMucDuLieu.Lay(cauHinh);
        string thuMuc = Path.Combine(thuMucGoc, "faces", tenDangNhap);
        Directory.CreateDirectory(thuMuc);
        foreach (var cu in Directory.GetFiles(thuMuc, "0?.jpg")) File.Delete(cu);

        var moi = new List<KhuonMat>();
        for (int i = 0; i < cacAnh.Count; i++)
        {
            string tenFile = $"{i + 1:00}.jpg";
            await File.WriteAllBytesAsync(Path.Combine(thuMuc, tenFile), MaHoaJpg(cacAnh[i].Khung));
            moi.Add(new KhuonMat
            {
                NguoiDungId = nguoiDungId,
                ThuTu = i + 1,
                Embedding = MemoryMarshal.AsBytes(cacAnh[i].Embedding.AsSpan()).ToArray(),
                AnhMau = Path.Combine("faces", tenDangNhap, tenFile),
                NgayTao = DateTime.Now,
            });
        }

        await using var db = await dbFactory.CreateDbContextAsync();
        await using var giaoDich = await db.Database.BeginTransactionAsync();
        await db.KhuonMat.Where(k => k.NguoiDungId == nguoiDungId).ExecuteDeleteAsync();
        db.KhuonMat.AddRange(moi);
        await db.SaveChangesAsync();
        await giaoDich.CommitAsync();
        logger.LogInformation("Đã lưu {SoAnh} ảnh khuôn mặt cho {TenDangNhap}", cacAnh.Count, tenDangNhap);
        await NapMauAsync();
    }

    private static byte[] MaHoaJpg(KhungHinh khung)
    {
        using var mat = Mat.FromPixelData(khung.Cao, khung.Rong, MatType.CV_8UC3, khung.Bgr);
        Cv2.ImEncode(".jpg", mat, out byte[] jpg, new ImageEncodingParam(ImwriteFlags.JpegQuality, 92));
        return jpg;
    }
}
