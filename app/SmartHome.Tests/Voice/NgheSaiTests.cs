using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

// Các câu model nghe sai khi thu giọng thật bằng mic laptop (17/12)
public class NgheSaiTests
{
    [Theory]
    [InlineData("tắt đèn phong cách", HanhDongGiongNoi.Tat, ThietBi.DenPhongKhach)]
    [InlineData("tắt đèn hình ra", HanhDongGiongNoi.Tat, ThietBi.DenHanhLang)]
    [InlineData("bật đèn hình lên", HanhDongGiongNoi.Bat, ThietBi.DenHanhLang)]
    [InlineData("tắt điển hình lên", HanhDongGiongNoi.Tat, ThietBi.DenHanhLang)]
    [InlineData("bật quạt hút mùi", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    public void VanHieuDung(string cau, HanhDongGiongNoi hd, ThietBi tb)
    {
        var kq = HieuLenh.Hieu(cau);
        Assert.Equal(hd, kq?.HanhDong);
        Assert.Equal(tb, kq?.ThietBi);
    }

    [Theory]
    [InlineData("đèn hành lang", ThietBi.DenHanhLang)]
    [InlineData("đền phong cách", ThietBi.DenPhongKhach)]
    [InlineData("quạt", ThietBi.Quat)]
    public void ThieuBatTat_HoiLai(string cau, ThietBi tb)
    {
        var kq = HieuLenh.Hieu(cau);
        Assert.Equal(HanhDongGiongNoi.ThieuHanhDong, kq?.HanhDong);
        Assert.Equal(tb, kq?.ThietBi);
    }

    [Fact]
    public void ThieuBatTat_TatCaDen_HoiLai()
    {
        var kq = HieuLenh.Hieu("tất cả đèn");
        Assert.Equal(HanhDongGiongNoi.ThieuHanhDong, kq?.HanhDong);
        Assert.True(kq?.TatCaDen);
    }

    [Fact]
    public void NongDoGa_LaCauHoiGas() =>
        Assert.Equal(CamBienHoi.Gas, HieuLenh.Hieu("nồng độ ga bao nhiêu")?.CamBien);

    [Theory]
    [InlineData("không tắt đèn phong cách")]
    [InlineData("đừng tắt đèn không ngủ")]
    [InlineData("không tắt đèn không ngủ")]
    [InlineData("tắt đèn không ngủ")]
    [InlineData("tắt đêm không ngủ")]
    [InlineData("tắt đèn không")]
    [InlineData("tắt đèn không ngủ được")]
    [InlineData("đêm không ngủ được")]
    [InlineData("bật phong cách")]
    [InlineData("đến hành lang đang bật")]
    [InlineData("phòng ngủ giúp tôi")]
    [InlineData("có")]
    public void KhongDoanLenh(string cau) => Assert.Null(HieuLenh.Hieu(cau));
}
