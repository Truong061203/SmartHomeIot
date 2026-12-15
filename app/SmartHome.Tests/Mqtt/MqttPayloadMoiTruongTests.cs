using SmartHome.Services.Mqtt;

namespace SmartHome.Tests.Mqtt;

public class MqttPayloadMoiTruongTests
{
    private static readonly DateTime Luc = new(2026, 12, 15, 8, 0, 0);

    [Fact]
    public void DocMoiTruong_PayloadDung_DocDuSoLieu()
    {
        var mt = MqttPayload.DocMoiTruong("{\"t\":28.5,\"h\":72,\"gas\":640,\"gas_state\":\"an_toan\"}", Luc);
        Assert.NotNull(mt);
        Assert.Equal(28.5, mt.NhietDo);
        Assert.Equal(72, mt.DoAm);
        Assert.Equal(640, mt.Gas);
        Assert.Equal("AN_TOAN", mt.TrangThaiGas);
        Assert.Equal(Luc, mt.Luc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong phai json")]
    [InlineData("{\"t\":28.5}")]
    [InlineData("{\"t\":\"x\",\"h\":1,\"gas\":1}")]
    public void DocMoiTruong_PayloadHong_Null(string payload) => Assert.Null(MqttPayload.DocMoiTruong(payload, Luc));
}
