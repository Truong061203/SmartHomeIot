using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SmartHome.Models;
using SmartHome.Services.Data;
using SmartHome.Services.Security;

namespace SmartHome.Tests.Data;

public sealed class LichSuCanhBaoTests : IDisposable, IDbContextFactory<SmartHomeDbContext>
{
    private static readonly BoLocLichSu HomNay = new(DateTime.Today, DateTime.Today.AddDays(1), null);
    private readonly SqliteConnection _ketNoi = new("Data Source=:memory:");
    private readonly LichSuService _lichSu;

    public LichSuCanhBaoTests()
    {
        _ketNoi.Open();
        _lichSu = new LichSuService(this);
        using var db = CreateDbContext();
        db.Database.EnsureCreated();
        foreach (var loai in Enum.GetValues<LoaiCanhBao>())
            db.CanhBao.Add(new CanhBao { Loai = loai, NoiDung = "thu", ThoiGian = DateTime.Today.AddHours(1) });
        db.SaveChanges();
    }

    public SmartHomeDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<SmartHomeDbContext>().UseSqlite(_ketNoi).Options);

    public void Dispose() => _ketNoi.Dispose();

    [Fact]
    public async Task ThanhVien_ChiThayGasVaOffline_AdminThayHet()
    {
        var thanhVien = await _lichSu.CanhBaoAsync(HomNay, PhanQuyen.LoaiCanhBaoThay(VaiTro.ThanhVien));
        var admin = await _lichSu.CanhBaoAsync(HomNay, PhanQuyen.LoaiCanhBaoThay(VaiTro.Admin));

        Assert.Equal(2, thanhVien.Count);
        Assert.DoesNotContain(thanhVien, c => c.Loai is LoaiCanhBao.NguoiLa or LoaiCanhBao.DotNhap);
        Assert.Equal(4, admin.Count);
    }

    [Fact]
    public async Task ThanhVienDanhDauTatCa_KhongMatDauChuaXemCuaAdmin()
    {
        await _lichSu.DanhDauTatCaDaXemAsync(PhanQuyen.LoaiCanhBaoThay(VaiTro.ThanhVien));

        var admin = await _lichSu.CanhBaoAsync(HomNay, PhanQuyen.LoaiCanhBaoThay(VaiTro.Admin));
        Assert.All(admin, c => Assert.Equal(c.Loai is LoaiCanhBao.Gas or LoaiCanhBao.Offline, c.DaXem));
    }
}
