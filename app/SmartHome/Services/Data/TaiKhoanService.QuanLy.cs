using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Security;

namespace SmartHome.Services.Data;

// Quan ly thanh vien (man Thanh vien): danh sach, sua, khoa, xoa, dat lai mat khau.
// Khong cho xoa / khoa / ha quyen Admin cuoi cung con hoat dong.
public sealed partial class TaiKhoanService
{
    public async Task<IReadOnlyList<ThanhVien>> DanhSachAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var soAnh = await db.KhuonMat.GroupBy(k => k.NguoiDungId)
            .Select(g => new { g.Key, SoAnh = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.SoAnh);
        var ds = await db.NguoiDung.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        return ds.Select(n => new ThanhVien(n.Id, n.TenDangNhap, n.HoTen, n.VaiTro, n.DuocMoCua, n.DangHoatDong,
            n.MatKhauBam.Length > 0, soAnh.GetValueOrDefault(n.Id))).ToList();
    }

    public async Task<KetQuaQuanLy> SuaAsync(ThongTinSuaThanhVien tt)
    {
        if (string.IsNullOrWhiteSpace(tt.HoTen)) return KetQuaQuanLy.ThieuHoTen;
        await using var db = await dbFactory.CreateDbContextAsync();
        var nguoi = await db.NguoiDung.FindAsync(tt.Id);
        if (nguoi is null) return KetQuaQuanLy.KhongTimThay;
        if (tt.VaiTro != VaiTro.Admin && await LaAdminCuoiAsync(db, nguoi)) return KetQuaQuanLy.AdminCuoi;
        // Admin phai dang nhap duoc app nen can mat khau
        if (tt.VaiTro == VaiTro.Admin && nguoi.MatKhauBam.Length == 0) return KetQuaQuanLy.AdminThieuMatKhau;

        nguoi.HoTen = tt.HoTen.Trim();
        nguoi.VaiTro = tt.VaiTro;
        nguoi.DuocMoCua = tt.DuocMoCua;
        await db.SaveChangesAsync();
        logger.LogInformation("Đã sửa thành viên {TenDangNhap}: vai trò {VaiTro}, mở cửa bằng mặt {DuocMoCua}",
            nguoi.TenDangNhap, nguoi.VaiTro, nguoi.DuocMoCua);
        return KetQuaQuanLy.ThanhCong;
    }

    public async Task<KetQuaQuanLy> DatHoatDongAsync(int id, bool hoatDong)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var nguoi = await db.NguoiDung.FindAsync(id);
        if (nguoi is null) return KetQuaQuanLy.KhongTimThay;
        if (!hoatDong && await LaAdminCuoiAsync(db, nguoi)) return KetQuaQuanLy.AdminCuoi;

        nguoi.DangHoatDong = hoatDong;
        await db.SaveChangesAsync();
        if (hoatDong) logger.LogInformation("Đã mở khóa tài khoản {TenDangNhap}", nguoi.TenDangNhap);
        else logger.LogInformation("Đã khóa tài khoản {TenDangNhap}", nguoi.TenDangNhap);
        return KetQuaQuanLy.ThanhCong;
    }

    // Xoa nguoi dung, anh khuon mat (CSDL xoa theo, thu muc data/faces/<ten>) . Log ra vao giu lai.
    public async Task<KetQuaQuanLy> XoaAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var nguoi = await db.NguoiDung.FindAsync(id);
        if (nguoi is null) return KetQuaQuanLy.KhongTimThay;
        if (await LaAdminCuoiAsync(db, nguoi)) return KetQuaQuanLy.AdminCuoi;

        db.NguoiDung.Remove(nguoi);
        await db.SaveChangesAsync();
        XoaThuMucAnh(nguoi.TenDangNhap);
        logger.LogInformation("Đã xoá thành viên {TenDangNhap}", nguoi.TenDangNhap);
        return KetQuaQuanLy.ThanhCong;
    }

    public async Task<KetQuaQuanLy> DatLaiMatKhauAsync(int id, string matKhau)
    {
        if (matKhau.Length < MatKhauToiThieu) return KetQuaQuanLy.MatKhauNgan;
        await using var db = await dbFactory.CreateDbContextAsync();
        var nguoi = await db.NguoiDung.FindAsync(id);
        if (nguoi is null) return KetQuaQuanLy.KhongTimThay;

        nguoi.MatKhauBam = BamMatKhau.Bam(matKhau);
        await db.SaveChangesAsync();
        logger.LogInformation("Đã đặt lại mật khẩu cho {TenDangNhap}", nguoi.TenDangNhap);
        return KetQuaQuanLy.ThanhCong;
    }

    private static async Task<bool> LaAdminCuoiAsync(SmartHomeDbContext db, NguoiDung nguoi) =>
        nguoi.VaiTro == VaiTro.Admin && nguoi.DangHoatDong &&
        !await db.NguoiDung.AnyAsync(x => x.Id != nguoi.Id && x.VaiTro == VaiTro.Admin && x.DangHoatDong);

    private void XoaThuMucAnh(string tenDangNhap)
    {
        if (cauHinh is null) return;
        string thuMuc = Path.Combine(ThuMucDuLieu.Lay(cauHinh), "faces", tenDangNhap);
        try
        {
            if (Directory.Exists(thuMuc)) Directory.Delete(thuMuc, recursive: true);
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Không xoá được thư mục ảnh {ThuMuc}, cần xoá tay", thuMuc);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Không xoá được thư mục ảnh {ThuMuc}, cần xoá tay", thuMuc);
        }
    }

    // "Nguyễn Thị Lan" -> "lan"; trung thi them so: lan2, lan3...
    private static async Task<string> TaoTenTuHoTenAsync(SmartHomeDbContext db, string hoTen)
    {
        string[] tu = BoDau(hoTen).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string goc = tu.Length > 0 && tu[^1].Length >= 3 ? tu[^1] : string.Concat(tu);
        if (goc.Length < 3) goc = (goc + "_tv")[..Math.Max(3, goc.Length)].PadRight(3, '_');
        if (goc.Length > 20) goc = goc[..20];

        string ten = goc;
        for (int i = 2; await db.NguoiDung.AnyAsync(x => x.TenDangNhap == ten); i++) ten = goc + i;
        return ten;
    }

    // Bo dau tieng Viet, chi giu a-z, 0-9 va dau cach
    private static string BoDau(string chuoi)
    {
        var sb = new StringBuilder();
        foreach (char c in chuoi.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or ' ') sb.Append(c);
        }
        return sb.ToString();
    }
}
