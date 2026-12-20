using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartHome.Services.Mqtt;
using SmartHome.Models;
using SmartHome.Services.Usb;

namespace SmartHome.Tests.Usb;

public class UsbDuPhongTests
{
    [Fact]
    public async Task MqttPhucHoi_BoAnhUsbCu_KhongDungLaiKhiRotLanHai()
    {
        await using var m = new MqttService(Options.Create(new CauHinhMqtt()), NullLogger<MqttService>.Instance);
        m.NhanUsb(AnhUsb.Parse(Mau));
        Assert.True(m.QuaUsb);
        Assert.True(m.QuatBiKhoaGas);
        Assert.False(m.Esp32Online);
        Assert.False(await m.GuiUsbAsync(ThietBi.Cua, true, CancellationToken.None));
        m.DocStateThietBi("home/den/phongkhach/state", "OFF", true);
        Assert.True(m.TrangThaiTuEsp32(ThietBi.DenPhongKhach));
        m.DoiEsp32(true);
        m.NhanUsb(AnhUsb.Parse(Mau));
        Assert.False(m.QuaUsb);
        Assert.False(m.TrangThaiTuEsp32(ThietBi.DenPhongKhach));
        m.DoiEsp32(false);
        Assert.False(m.QuaUsb);
        m.NhanUsb(AnhUsb.Parse(Mau));
        Assert.True(m.QuaUsb);
        m.NhanUsb(null);
        m.NhanUsb(null);
        Assert.True(m.QuaUsb);
        m.NhanUsb(AnhUsb.Parse(Mau));
        m.NhanUsb(null);
        m.NhanUsb(null);
        Assert.True(m.QuaUsb);
        m.NhanUsb(null);
        Assert.False(m.QuaUsb);
    }
    private const string Mau = """{"id":9,"ok":true,"name":"SmartHome","next":123,"pk":1,"pn":0,"hl":1,"fan":1,"t":25.4,"h":60,"gas":600,"gas_state":"CANH_BAO"}""";

    [Theory]
    [InlineData("CANH_BAO", true)]
    [InlineData("THONG_GIO", true)]
    [InlineData("AN_TOAN", false)]
    public void DocDuTrangThai(string gas, bool khoa)
    {
        var a = AnhUsb.Parse(Mau.Replace("CANH_BAO", gas));
        Assert.NotNull(a);
        Assert.Equal(khoa, a.Khoa);
        Assert.True(a.Doc(ThietBi.DenPhongKhach));
        Assert.False(a.Doc(ThietBi.DenPhongNgu));
        Assert.True(a.Doc(ThietBi.DenHanhLang));
        Assert.True(a.Doc(ThietBi.Quat));
        Assert.Equal(25.4, a.MoiTruong.NhietDo);
        Assert.Null(AnhUsb.MaThietBi(ThietBi.Cua));
        Assert.Null(a.Doc(ThietBi.Cua));
    }

    [Theory]
    [InlineData("CANH_BAO", "UNKNOWN")]
    [InlineData("SmartHome", "Other")]
    [InlineData("123", "0")]
    [InlineData("true", "false")]
    [InlineData("fan", "xxx")]
    [InlineData("\"pk\":1", "\"pk\":2")]
    public void LoaiPhanHoiKhongHopLe(string cu, string moi) =>
        Assert.Null(AnhUsb.Parse(Mau.Replace(cu, moi)));
}