using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using SmartHome.Models;
using SmartHome.Services.Data;

namespace SmartHome.Tests.Data;

public sealed class TaiKhoanServiceTests : IDisposable
{
    private readonly SqliteConnection _ketNoi = new("Data Source=:memory:");
    private readonly DbContextOptions<SmartHomeDbContext> _tuyChon;
    private readonly TaiKhoanService _service;

    public TaiKhoanServiceTests()
    {
        _ketNoi.Open();
        _tuyChon = new DbContextOptionsBuilder<SmartHomeDbContext>().UseSqlite(_ketNoi).Options;
        using (var db = new SmartHomeDbContext(_tuyChon))
            db.Database.EnsureCreated();
        _service = new TaiKhoanService(new PooledDbContextFactory<SmartHomeDbContext>(_tuyChon),
            NullLogger<TaiKhoanService>.Instance);
    }

    public void Dispose() => _ketNoi.Dispose();

    private static ThongTinTaiKhoan Tt(string ten = "truong", string matKhau = "matkhau1", VaiTro vaiTro = VaiTro.Admin) =>
        new(ten, matKhau, "Nguyễn Đan Trường", vaiTro, true);

    [Fact]
    public async Task Tao_RoiDangNhap_ThanhCong()
    {
        Assert.False(await _service.CoAdminAsync());
        var kq = await _service.TaoAsync(Tt());

        Assert.True(kq.ThanhCong);
        Assert.True(await _service.CoAdminAsync());
        var phien = await _service.DangNhapAsync("truong", "matkhau1");
        Assert.NotNull(phien);
        Assert.Equal(VaiTro.Admin, phien.VaiTro);
        Assert.Equal(kq.Id, phien.Id);
    }

    [Theory]
    [InlineData("Truong")]
    [InlineData("tr")]
    [InlineData("trường")]
    [InlineData("truong nguyen")]
    public async Task TenKhongHopLe_BiTuChoi(string ten)
    {
        var kq = await _service.TaoAsync(Tt(ten));
        Assert.Equal(LoiTaiKhoan.TenKhongHopLe, kq.Loi);
    }

    [Fact]
    public async Task TrungTen_VaMatKhauNgan_BiTuChoi()
    {
        await _service.TaoAsync(Tt());
        Assert.Equal(LoiTaiKhoan.TrungTen, (await _service.TaoAsync(Tt())).Loi);
        Assert.Equal(LoiTaiKhoan.MatKhauNgan, (await _service.TaoAsync(Tt("lan", "12345"))).Loi);
    }

    [Fact]
    public async Task DangNhapSai_TraNull_KhongNem()
    {
        await _service.TaoAsync(Tt());
        Assert.Null(await _service.DangNhapAsync("truong", "sai-mat-khau"));
        Assert.Null(await _service.DangNhapAsync("khongco", "matkhau1"));
    }

    [Fact]
    public async Task TaiKhoanBiKhoa_KhongDangNhapDuoc()
    {
        var kq = await _service.TaoAsync(Tt());
        using (var db = new SmartHomeDbContext(_tuyChon))
            db.NguoiDung.Where(x => x.Id == kq.Id).ExecuteUpdate(s => s.SetProperty(x => x.DangHoatDong, false));

        Assert.Null(await _service.DangNhapAsync("truong", "matkhau1"));
        Assert.False(await _service.KiemTraMatKhauAsync(kq.Id!.Value, "matkhau1"));
    }

    [Fact]
    public async Task KiemTraMatKhau_DungSai()
    {
        var kq = await _service.TaoAsync(Tt());
        Assert.True(await _service.KiemTraMatKhauAsync(kq.Id!.Value, "matkhau1"));
        Assert.False(await _service.KiemTraMatKhauAsync(kq.Id!.Value, "matkhau2"));
    }
}
