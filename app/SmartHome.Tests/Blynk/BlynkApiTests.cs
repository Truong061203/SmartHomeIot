using SmartHome.Models;
using SmartHome.Services.Blynk;
using SmartHome.Services.Security;

namespace SmartHome.Tests.Blynk;

public class BlynkApiTests
{
    [Theory]
    [InlineData(4, ThietBi.DenPhongKhach)]
    [InlineData(5, ThietBi.DenHanhLang)]
    [InlineData(6, ThietBi.DenPhongNgu)]
    [InlineData(7, ThietBi.Quat)]
    public void Pin_va_thiet_bi_khop_hai_chieu(int pin, ThietBi tb)
    {
        Assert.Equal(tb, BlynkApi.ThietBiTheoPin(pin));
        Assert.Equal(pin, BlynkApi.PinThietBi(tb));
    }

    [Fact]
    public void Pin_ngoai_V4_V7_khong_phai_thiet_bi() => Assert.Null(BlynkApi.ThietBiTheoPin(3));

    [Fact]
    public void Url_doc_va_ghi_dung_dinh_dang()
    {
        Assert.Equal("/external/api/get?token=a%20b&v0&v4", BlynkApi.UrlDoc("a b", [0, 4]));
        Assert.Equal("/external/api/batch/update?token=T&v1=25.5&v8=1",
            BlynkApi.UrlGhi("T", [new(1, "25.5"), new(8, "1")]));
    }

    [Fact]
    public void Doc_tra_loi_chap_nhan_chuoi_va_so_bo_khoa_la()
    {
        var kq = BlynkApi.DocTraLoi("""{"v0":"1","v4":0,"abc":"x"}""");
        Assert.Equal("1", kq![0]);
        Assert.Equal("0", kq[4]);
        Assert.Equal(2, kq.Count);
    }

    [Fact]
    public void Doc_tra_loi_sai_dinh_dang_tra_null()
    {
        Assert.Null(BlynkApi.DocTraLoi("khong phai json"));
        Assert.Null(BlynkApi.DocTraLoi("[1]"));
    }

    [Fact]
    public void Gia_tri_cua_theo_trang_thai()
    {
        Assert.Equal("1", BlynkApi.GiaTriCua(TrangThaiCua.Mo));
        Assert.Equal("0", BlynkApi.GiaTriCua(TrangThaiCua.Dong));
        Assert.Null(BlynkApi.GiaTriCua(TrangThaiCua.KhongRo));
    }

    [Fact]
    public void Token_ma_hoa_roi_giai_ra_nhu_cu_va_khong_lo_ban_ro()
    {
        string ma = MaHoaToken.Ma("tokenGiaDeTest");
        Assert.DoesNotContain("tokenGiaDeTest", ma);
        Assert.Equal("tokenGiaDeTest", MaHoaToken.Giai(ma));
    }

    [Fact]
    public void Giai_chuoi_hong_hoac_rong_tra_null()
    {
        Assert.Null(MaHoaToken.Giai(null));
        Assert.Null(MaHoaToken.Giai("khong-phai-base64!"));
        Assert.Null(MaHoaToken.Giai(Convert.ToBase64String([1, 2, 3])));
    }
}
