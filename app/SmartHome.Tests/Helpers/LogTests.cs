using Serilog;
using Serilog.Core;
using Serilog.Events;
using SmartHome.Helpers;

namespace SmartHome.Tests.Helpers;

public class LogTests
{
    [Theory]
    [InlineData("""{"loai":"CUA","old":"1111","new":"2222","by":"a"}""", """{"loai":"CUA","old":"***","new":"***","by":"a"}""")]
    [InlineData("password=abc123;host=x", "password=***;host=x")]
    [InlineData("pin: 9999 sai", "pin: *** sai")]
    [InlineData("{'mat_khau':'xyz'}", "{'mat_khau':'***'}")]
    public void Che_ThayGiaTriNhayCam(string vao, string mongDoi)
    {
        Assert.Equal(mongDoi, CheBiMatLog.Che(vao));
    }

    [Theory]
    [InlineData("Mo cua boi Truong")]
    [InlineData("""{"cmd":"OPEN","by":"Truong","ts":1765600000}""")]
    [InlineData("Ban tin moi tu ESP32")]
    public void Che_GiuNguyenChuoiBinhThuong(string vao)
    {
        Assert.Equal(vao, CheBiMatLog.Che(vao));
    }

    [Fact]
    public void Enricher_CheThuocTinhTheoTenVaNoiDung()
    {
        var dong = GhiMotDong(l => l.Information("Doi PIN {Pin} payload {Payload} boi {NguoiDung}",
            "1234", """{"old":"1111","new":"2222"}""", "Truong"));

        Assert.Equal("***", ((ScalarValue)dong.Properties["Pin"]).Value);
        Assert.Equal("""{"old":"***","new":"***"}""", ((ScalarValue)dong.Properties["Payload"]).Value);
        Assert.Equal("Truong", ((ScalarValue)dong.Properties["NguoiDung"]).Value);
    }

    [Fact]
    public void Enricher_InMaSuKien()
    {
        var coMa = GhiMotDong(l => l.ForContext("EventId", new { SuKienLog.CuaMo.Id, SuKienLog.CuaMo.Name }, destructureObjects: true)
            .Information("Mo cua"));
        var khongMa = GhiMotDong(l => l.Information("Binh thuong"));

        Assert.Equal("[CUA_MO] ", ((ScalarValue)coMa.Properties[MaSuKienEnricher.TenThuocTinh]).Value);
        Assert.Equal(string.Empty, ((ScalarValue)khongMa.Properties[MaSuKienEnricher.TenThuocTinh]).Value);
    }

    private static LogEvent GhiMotDong(Action<Serilog.ILogger> ghi)
    {
        var bat = new BatDong();
        using (var logger = new LoggerConfiguration()
            .Enrich.With(new MaSuKienEnricher(), new CheBiMatEnricher())
            .WriteTo.Sink(bat)
            .CreateLogger())
        {
            ghi(logger);
        }
        return Assert.Single(bat.Dong);
    }

    private sealed class BatDong : ILogEventSink
    {
        public List<LogEvent> Dong { get; } = [];
        public void Emit(LogEvent logEvent) => Dong.Add(logEvent);
    }
}
