using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Security;

namespace SmartHome.Tests.Security;

public class ChongDoanMatKhauTests
{
    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 15, 8, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan t) => _now += t;
    }

    private static (ChongDoanMatKhau Dem, FakeTimeProvider Gio) Tao(CauHinhKhoaMatKhau? cauHinh = null)
    {
        var gio = new FakeTimeProvider();
        return (new ChongDoanMatKhau(NullLogger<ChongDoanMatKhau>.Instance, Options.Create(cauHinh ?? new CauHinhKhoaMatKhau()), gio), gio);
    }

    [Fact]
    public void Sai4Lan_ChuaKhoa()
    {
        var (dem, _) = Tao();
        for (int i = 0; i < 4; i++) dem.GhiSai("lan");
        Assert.Equal(0, dem.GiayKhoaConLai("lan"));
    }

    [Fact]
    public void Sai5Lan_Khoa60Giay_RoiTuMo()
    {
        var (dem, gio) = Tao();
        for (int i = 0; i < 5; i++) dem.GhiSai("lan");
        Assert.Equal(60, dem.GiayKhoaConLai("lan"));
        gio.Advance(TimeSpan.FromSeconds(20));
        Assert.Equal(40, dem.GiayKhoaConLai("lan"));
        gio.Advance(TimeSpan.FromSeconds(41));
        Assert.Equal(0, dem.GiayKhoaConLai("lan"));
    }

    [Fact]
    public void DungMatKhau_DemLaiTuDau()
    {
        var (dem, _) = Tao();
        for (int i = 0; i < 4; i++) dem.GhiSai("lan");
        dem.GhiDung("lan");
        dem.GhiSai("lan");
        Assert.Equal(0, dem.GiayKhoaConLai("lan"));
    }

    [Fact]
    public void KhoaTheoTenRieng_KhongPhanBietHoaThuong()
    {
        var (dem, _) = Tao();
        for (int i = 0; i < 5; i++) dem.GhiSai("Lan");
        Assert.True(dem.GiayKhoaConLai("lan") > 0);
        Assert.Equal(0, dem.GiayKhoaConLai("truong"));
    }

    [Fact]
    public void DatSo0_TatKhoa()
    {
        var (dem, _) = Tao(new CauHinhKhoaMatKhau { SoLanSaiToiDa = 0 });
        for (int i = 0; i < 20; i++) dem.GhiSai("lan");
        Assert.Equal(0, dem.GiayKhoaConLai("lan"));
    }

    [Fact]
    public void DoiCauHinh_3Lan_30Giay()
    {
        var (dem, _) = Tao(new CauHinhKhoaMatKhau { SoLanSaiToiDa = 3, GiayKhoa = 30 });
        for (int i = 0; i < 3; i++) dem.GhiSai("lan");
        Assert.Equal(30, dem.GiayKhoaConLai("lan"));
    }
}
