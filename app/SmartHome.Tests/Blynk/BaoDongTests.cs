using SmartHome.Models;
using SmartHome.Services.Blynk;

namespace SmartHome.Tests.Blynk;

public class BaoDongTests
{
    private static readonly DateTime T0 = new(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Url_su_kien_dung_ma_bao_dong_va_ma_hoa_mo_ta()
    {
        string url = BlynkApi.UrlSuKien("ab c", "Gas & khói");
        Assert.Equal("/external/api/logEvent?token=ab%20c&code=bao_dong&description=Gas%20%26%20kh%C3%B3i", url);
    }

    [Theory]
    [InlineData(null, "CANH_BAO", true)]
    [InlineData("AN_TOAN", "CANH_BAO", true)]
    [InlineData("THONG_GIO", "CANH_BAO", true)]
    [InlineData("CANH_BAO", "CANH_BAO", false)]
    [InlineData("CANH_BAO", "THONG_GIO", false)]
    [InlineData("AN_TOAN", "AN_TOAN", false)]
    public void Gas_chi_bao_khi_vua_sang_canh_bao(string? truoc, string nay, bool bao)
    {
        Assert.Equal(bao, BlynkApi.GasVuaCanhBao(truoc, nay));
    }

    [Fact]
    public void Gioi_han_60s_cho_moi_loai()
    {
        var gh = new GioiHanBaoDong();
        Assert.True(gh.ChoPhep(LoaiCanhBao.NguoiLa, T0));
        Assert.False(gh.ChoPhep(LoaiCanhBao.NguoiLa, T0.AddSeconds(59)));
        Assert.True(gh.ChoPhep(LoaiCanhBao.Gas, T0.AddSeconds(10)));
        Assert.True(gh.ChoPhep(LoaiCanhBao.NguoiLa, T0.AddSeconds(60)));
    }

    [Fact]
    public void Lan_bi_chan_khong_doi_moc_thoi_gian()
    {
        var gh = new GioiHanBaoDong();
        gh.ChoPhep(LoaiCanhBao.Gas, T0);
        gh.ChoPhep(LoaiCanhBao.Gas, T0.AddSeconds(30));
        Assert.True(gh.ChoPhep(LoaiCanhBao.Gas, T0.AddSeconds(61)));
    }

    [Fact]
    public void Pin_esp32_la_v9()
    {
        Assert.Equal(9, BlynkApi.PinEsp32);
        Assert.DoesNotContain(BlynkApi.PinEsp32, BlynkApi.PinNhanLenh);
    }
}
