using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Mqtt;

namespace SmartHome.Tests.Mqtt;

public class MqttPayloadGasTests
{
    [Theory]
    [InlineData("""{"t":28.5,"h":70,"gas":900,"gas_state":"AN_TOAN"}""", false)]
    [InlineData("""{"t":28.5,"h":70,"gas":2000,"gas_state":"CANH_BAO"}""", true)]
    [InlineData("""{"gas_state":"THONG_GIO"}""", true)]
    [InlineData("""{"gas_state":"THONG GIO"}""", true)]
    [InlineData("""{"gas_state":"AN TOAN"}""", false)]
    public void DocGasKhoaQuat_DungTrangThai(string payload, bool mong) =>
        Assert.Equal(mong, MqttPayload.DocGasKhoaQuat(payload));

    [Theory]
    [InlineData("khong phai json")]
    [InlineData("""{"t":1}""")]
    [InlineData("""{"gas_state":"LA"}""")]
    [InlineData("[1]")]
    public void DocGasKhoaQuat_PayloadHong_Null(string payload) => Assert.Null(MqttPayload.DocGasKhoaQuat(payload));

    [Fact]
    public void DongPhuLenh_NguonApp_CoTenNguoi()
    {
        var l = new LenhCuoi(ThietBi.Quat, "ON", new DateTime(2026, 12, 15, 19, 40, 0), "truong", NguonLenh.Button);
        Assert.Equal("Bật lúc 19:40 · bởi truong (app)", NhanLichSu.DongPhuLenh(l));
    }

    [Fact]
    public void DongPhuLenh_NguonKhac_ChiGio()
    {
        var l = new LenhCuoi(ThietBi.DenPhongNgu, "OFF", new DateTime(2026, 12, 15, 7, 5, 0), "truong", NguonLenh.Voice);
        Assert.Equal("Tắt lúc 07:05", NhanLichSu.DongPhuLenh(l));
    }
}
