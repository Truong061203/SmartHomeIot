using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;

namespace SmartHome.Services.Data;

public sealed partial class TaiKhoanService(
    IDbContextFactory<SmartHomeDbContext> dbFactory,
    ILogger<TaiKhoanService> logger,
    IConfiguration? cauHinh = null) : ITaiKhoanService
{
    public const int MatKhauToiThieu = 8;

    // Chuoi bam gia de ten khong ton tai van ton thoi gian nhu ten co that
    private static readonly string BamGia = BamMatKhau.Bam("khong-dung");

    [GeneratedRegex("^[a-z0-9_]{3,24}$")]
    private static partial Regex MauTenDangNhap();

    public async Task<bool> CoAdminAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.NguoiDung.AnyAsync(x => x.VaiTro == VaiTro.Admin);
    }

    // Ten dang nhap bo trong (thanh vien chi dung khuon mat): tu tao tu ho ten.
    // Mat khau bo trong: luu chuoi rong, khong dang nhap app duoc.
    public async Task<KetQuaTaoTaiKhoan> TaoAsync(ThongTinTaiKhoan tt)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        if (string.IsNullOrWhiteSpace(tt.TenDangNhap) && !string.IsNullOrWhiteSpace(tt.HoTen))
            tt = tt with { TenDangNhap = await TaoTenTuHoTenAsync(db, tt.HoTen) };

        var loi = KiemTraThongTin(tt);
        if (loi is not null) return KetQuaTaoTaiKhoan.TuChoi(loi.Value);

        if (await db.NguoiDung.AnyAsync(x => x.TenDangNhap == tt.TenDangNhap))
            return KetQuaTaoTaiKhoan.TuChoi(LoiTaiKhoan.TrungTen);

        var nguoi = new NguoiDung
        {
            TenDangNhap = tt.TenDangNhap,
            MatKhauBam = tt.MatKhau.Length == 0 ? "" : BamMatKhau.Bam(tt.MatKhau),
            HoTen = tt.HoTen.Trim(),
            VaiTro = tt.VaiTro,
            DuocMoCua = tt.DuocMoCua,
            DangHoatDong = true,
            NgayTao = DateTime.Now,
        };
        db.NguoiDung.Add(nguoi);
        await db.SaveChangesAsync();
        logger.LogInformation("Đã tạo tài khoản {TenDangNhap}, vai trò {VaiTro}", nguoi.TenDangNhap, nguoi.VaiTro);
        return KetQuaTaoTaiKhoan.Tao(nguoi.Id);
    }

    public async Task<NguoiDungPhien?> DangNhapAsync(string ten, string matKhau)
    {
        string tenChuan = ten.Trim().ToLowerInvariant();
        await using var db = await dbFactory.CreateDbContextAsync();
        var nguoi = await db.NguoiDung.AsNoTracking().FirstOrDefaultAsync(x => x.TenDangNhap == tenChuan);

        bool dungMatKhau = BamMatKhau.Dung(matKhau, nguoi?.MatKhauBam ?? BamGia);
        if (nguoi is null || !dungMatKhau || !nguoi.DangHoatDong)
        {
            logger.LogWarning(SuKienLog.DangNhapSai, "Đăng nhập {TenDangNhap} thất bại", tenChuan);
            return null;
        }

        logger.LogInformation(SuKienLog.DangNhap, "Đăng nhập {TenDangNhap} thành công", tenChuan);
        return new NguoiDungPhien(nguoi.Id, nguoi.TenDangNhap, nguoi.HoTen, nguoi.VaiTro);
    }

    public async Task<NguoiDungPhien?> LayAdminDauTienAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.NguoiDung.AsNoTracking()
            .Where(x => x.VaiTro == VaiTro.Admin && x.DangHoatDong)
            .OrderBy(x => x.Id)
            .Select(x => new NguoiDungPhien(x.Id, x.TenDangNhap, x.HoTen, x.VaiTro))
            .FirstOrDefaultAsync();
    }

    public async Task<bool> KiemTraMatKhauAsync(int nguoiDungId, string matKhau)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        string? bam = await db.NguoiDung.Where(x => x.Id == nguoiDungId && x.DangHoatDong)
            .Select(x => x.MatKhauBam).FirstOrDefaultAsync();
        return bam is not null && BamMatKhau.Dung(matKhau, bam);
    }

    private static LoiTaiKhoan? KiemTraThongTin(ThongTinTaiKhoan tt)
    {
        // Kiem tra ho ten truoc: ten dang nhap rong cung do thieu ho ten (xem TaoAsync),
        // bao loi ten dang nhap luc nay se sai nguyen nhan.
        if (string.IsNullOrWhiteSpace(tt.HoTen)) return LoiTaiKhoan.ThieuHoTen;
        if (!MauTenDangNhap().IsMatch(tt.TenDangNhap)) return LoiTaiKhoan.TenKhongHopLe;
        // Admin bat buoc co mat khau; nguoi khac bo trong duoc
        bool boTrong = tt.MatKhau.Length == 0 && tt.VaiTro != VaiTro.Admin;
        if (!boTrong && tt.MatKhau.Length < MatKhauToiThieu) return LoiTaiKhoan.MatKhauNgan;
        return null;
    }
}
