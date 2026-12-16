using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using SmartHome.Models;
using SmartHome.Services.Data;

namespace SmartHome.Tests.Data;

// Luat quan ly thanh vien: Admin cuoi, tai khoan khong mat khau, tu sinh ten dang nhap
public sealed class TaiKhoanServiceQuanLyTests : IDisposable
{
    private readonly SqliteConnection _ketNoi = new("Data Source=:memory:");
    private readonly TaiKhoanService _service;

    public TaiKhoanServiceQuanLyTests()
    {
        _ketNoi.Open();
        var tuyChon = new DbContextOptionsBuilder<SmartHomeDbContext>().UseSqlite(_ketNoi).Options;
        using (var db = new SmartHomeDbContext(tuyChon))
            db.Database.EnsureCreated();
        _service = new TaiKhoanService(new PooledDbContextFactory<SmartHomeDbContext>(tuyChon),
            NullLogger<TaiKhoanService>.Instance);
    }

    public void Dispose() => _ketNoi.Dispose();

    private async Task<int> TaoAsync(string ten, string matKhau, VaiTro vaiTro, string hoTen = "Nguyễn Đan Trường")
    {
        var kq = await _service.TaoAsync(new ThongTinTaiKhoan(ten, matKhau, hoTen, vaiTro, true));
        Assert.True(kq.ThanhCong);
        return kq.Id!.Value;
    }

    [Fact]
    public async Task AdminCuoi_KhongXoaKhoaHaQuyenDuoc()
    {
        var id = await TaoAsync("truong", "matkhau1", VaiTro.Admin);

        Assert.Equal(KetQuaQuanLy.AdminCuoi, await _service.XoaAsync(id));
        Assert.Equal(KetQuaQuanLy.AdminCuoi, await _service.DatHoatDongAsync(id, false));
        Assert.Equal(KetQuaQuanLy.AdminCuoi,
            await _service.SuaAsync(new ThongTinSuaThanhVien(id, "Trường", VaiTro.ThanhVien, true)));
    }

    [Fact]
    public async Task ThanhVienKhongMatKhau_KhongDangNhapDuoc()
    {
        await TaoAsync("lan", "", VaiTro.ThanhVien);
        Assert.Null(await _service.DangNhapAsync("lan", ""));
    }

    [Fact]
    public async Task TenTrong_TuSinhTuHoTen()
    {
        await TaoAsync("", "", VaiTro.ThanhVien, "Nguyễn Thị Lan");
        await TaoAsync("", "", VaiTro.ThanhVien, "Trần Lan");

        var ds = await _service.DanhSachAsync();
        Assert.Contains(ds, x => x.TenDangNhap == "lan");
        Assert.Contains(ds, x => x.TenDangNhap == "lan2");
        Assert.All(ds, x => Assert.False(x.CoMatKhau));
    }

    [Fact]
    public async Task AdminKhongMatKhau_BiTuChoi()
    {
        var kq = await _service.TaoAsync(new ThongTinTaiKhoan("truong", "", "Trường", VaiTro.Admin, true));
        Assert.Equal(LoiTaiKhoan.MatKhauNgan, kq.Loi);
    }

    [Fact]
    public async Task DatLaiMatKhau_CanDu8KyTu()
    {
        await TaoAsync("truong", "matkhau1", VaiTro.Admin);
        var id = await TaoAsync("lan", "", VaiTro.ThanhVien);

        Assert.Equal(KetQuaQuanLy.MatKhauNgan, await _service.DatLaiMatKhauAsync(id, "1234567"));
        Assert.Equal(KetQuaQuanLy.ThanhCong, await _service.DatLaiMatKhauAsync(id, "12345678"));
        Assert.NotNull(await _service.DangNhapAsync("lan", "12345678"));
    }

    [Fact]
    public async Task NangAdmin_KhiChuaCoMatKhau_BiTuChoi()
    {
        await TaoAsync("truong", "matkhau1", VaiTro.Admin);
        var id = await TaoAsync("lan", "", VaiTro.ThanhVien);

        Assert.Equal(KetQuaQuanLy.AdminThieuMatKhau,
            await _service.SuaAsync(new ThongTinSuaThanhVien(id, "Lan", VaiTro.Admin, true)));
    }
}
