using SmartHome.Models;
using SmartHome.Services.Usb;

namespace SmartHome.Tests.Usb;

public class UsbPhanHoiTests
{
    [Fact]
    public void TaoLenh_ThoatKyTuDacBietTrongMatKhau()
    {
        string s = UsbPhanHoi.TaoLenh(3, "connect", "Nha \"A\"", "mk\\1", "192.168.1.20");
        Assert.Contains("\"cmd\":\"connect\"", s);
        Assert.Contains("\\\"A\\\"", s);
        Assert.Contains("mk\\\\1", s);
    }

    [Theory]
    [InlineData("{\"id\":4,\"ok\":true}", 4, true)]
    [InlineData("{\"id\":4,\"ok\":true}", 5, false)]
    [InlineData("[1234][WIFI] Ket noi", 4, false)]
    [InlineData("{hong", 4, false)]
    public void LaPhanHoi_ChiNhanDongJsonDungId(string dong, int id, bool mong) =>
        Assert.Equal(mong, UsbPhanHoi.LaPhanHoi(dong, id));

    [Fact]
    public void DocHandshake_DungTenSmartHome()
    {
        var e = UsbPhanHoi.DocHandshake("{\"id\":1,\"ok\":true,\"name\":\"SmartHome\",\"fw\":\"3.0\",\"configured\":true}", "COM5");
        Assert.NotNull(e);
        Assert.Equal("COM5", e.Cong);
        Assert.True(e.DaCauHinh);
        Assert.Null(UsbPhanHoi.DocHandshake("{\"id\":1,\"ok\":true,\"name\":\"Khac\"}", "COM6"));
    }

    [Fact]
    public void DocQuet_BoTrungTenVaXepTheoSongManh()
    {
        const string dong = "{\"id\":2,\"ok\":true,\"list\":[{\"ssid\":\"A\",\"rssi\":-80,\"locked\":true},{\"ssid\":\"B\",\"rssi\":-50,\"locked\":false},{\"ssid\":\"A\",\"rssi\":-60,\"locked\":true}]}";
        var kq = UsbPhanHoi.DocQuet(dong);
        Assert.True(kq.Ok);
        Assert.Equal(["B", "A"], kq.DanhSachMang.Select(m => m.Ssid));
        Assert.Equal(-60, kq.DanhSachMang[1].Rssi);
    }

    [Theory]
    [InlineData("WRONG_PASS", LoiUsb.SaiMatKhau)]
    [InlineData("NO_AP", LoiUsb.KhongThayMang)]
    [InlineData("NO_BROKER", LoiUsb.KhongToiBroker)]
    [InlineData("TIMEOUT", LoiUsb.HetGio)]
    [InlineData("BAD_CMD", LoiUsb.LenhSai)]
    public void DocKetNoi_DoiMaLoiThanhLoiUsb(string ma, LoiUsb mong) =>
        Assert.Equal(mong, UsbPhanHoi.DocKetNoi($"{{\"id\":3,\"ok\":false,\"err\":\"{ma}\"}}").Loi);

    [Fact]
    public void DocKetNoi_ThanhCongLayIp()
    {
        var kq = UsbPhanHoi.DocKetNoi("{\"id\":3,\"ok\":true,\"ip\":\"192.168.1.55\"}");
        Assert.True(kq.Ok);
        Assert.Equal("192.168.1.55", kq.Ip);
    }
}
