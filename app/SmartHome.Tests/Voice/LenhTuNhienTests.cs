using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class LenhTuNhienTests
{
    [Theory]
    [InlineData("Đừng bật quạt")]
    [InlineData("Không tắt đèn phòng ngủ")]
    [InlineData("tất cả đèn")]
    [InlineData("bật đèn phòng khách và máy lạnh")]
    [InlineData("bật quạt và")]
    [InlineData("quạt đã bật chưa?")]
    [InlineData("tắt đèn phòng ngủ hoặc quạt")]
    [InlineData("bật đèn phòng ngủ, tắt quạt")]
    [InlineData("bật rồi tắt quạt")]
    [InlineData("bật đèn phòng khách và mở cửa")]
    [InlineData("Bật đèn")]
    [InlineData("bật đèn phòng khách đừng bật quạt")]
    public void KhongGuiLenh(string cau)
    {
        Assert.False(HieuLenh.Hieu(cau)?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
    }

    [Theory]
    [InlineData("tắt quạt phòng ngủ", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("Tắt đèn phòng khách một chút.", HanhDongGiongNoi.Tat, ThietBi.DenPhongKhach)]
    [InlineData("Bật đèn của phòng khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("Tắt đèn của phòng ngủ", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("Bật giúp tôi đèn phòng khách nhé!", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    public void DungDich(string cau, HanhDongGiongNoi hd, ThietBi tb)
    {
        var kq = HieuLenh.Hieu(cau);
        Assert.Equal(hd, kq?.HanhDong);
        Assert.Equal(tb, kq?.ThietBi);
    }
    [Theory]
    [InlineData("Bật đèn phòng khách và quạt", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach, ThietBi.Quat)]
    [InlineData("Tắt đèn phòng ngủ và hành lang", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu, ThietBi.DenHanhLang)]
    public void NhieuDich(string cau, HanhDongGiongNoi hd, ThietBi mot, ThietBi hai)
    {
        var kq = HieuLenh.Hieu(cau);
        Assert.Equal(hd, kq?.HanhDong);
        Assert.Equal(new[] { mot, hai }, kq?.DanhSach);
    }

    [Fact]
    public void HoiLai()
    {
        Assert.Equal(HanhDongGiongNoi.ThieuPhong, HieuLenh.Hieu("bật đèn")?.HanhDong);
        Assert.Equal(HanhDongGiongNoi.NhieuLenh, HieuLenh.Hieu("bật đèn, tắt quạt")?.HanhDong);
    }
}
