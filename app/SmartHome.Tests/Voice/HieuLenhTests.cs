using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class HieuLenhTests
{
    [Theory]
    [InlineData("bật đèn phòng khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("tắt đèn phòng khách", HanhDongGiongNoi.Tat, ThietBi.DenPhongKhach)]
    [InlineData("mở đèn phòng ngủ", HanhDongGiongNoi.Bat, ThietBi.DenPhongNgu)]
    [InlineData("tắt đèn phòng ngủ", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("bật đèn hành lang", HanhDongGiongNoi.Bat, ThietBi.DenHanhLang)]
    [InlineData("tắt đèn hành lang", HanhDongGiongNoi.Tat, ThietBi.DenHanhLang)]
    [InlineData("bật quạt", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    [InlineData("tắt quạt", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("bậc đèn phòng khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)] // typo Whisper: "bậc" thay "bật"
    public void NhanDungThietBi(string cauNoi, HanhDongGiongNoi hanhDong, ThietBi thietBi)
    {
        var ket = HieuLenh.Hieu(cauNoi);
        Assert.NotNull(ket);
        Assert.Equal(hanhDong, ket!.HanhDong);
        Assert.Equal(thietBi, ket.ThietBi);
        Assert.False(ket.TatCaDen);
    }

    [Theory]
    [InlineData("bật tất cả đèn", HanhDongGiongNoi.Bat)]
    [InlineData("tắt tất cả đèn", HanhDongGiongNoi.Tat)]
    [InlineData("tắt hết đèn", HanhDongGiongNoi.Tat)]
    public void NhanDungTatCaDen(string cauNoi, HanhDongGiongNoi hanhDong)
    {
        var ket = HieuLenh.Hieu(cauNoi);
        Assert.NotNull(ket);
        Assert.Equal(hanhDong, ket!.HanhDong);
        Assert.True(ket.TatCaDen);
        Assert.Null(ket.ThietBi);
    }

    [Theory]
    [InlineData("nhiệt độ bao nhiêu", CamBienHoi.NhietDo)]
    [InlineData("độ ẩm bao nhiêu", CamBienHoi.DoAm)]
    [InlineData("gas thế nào", CamBienHoi.Gas)]
    public void NhanDungCauHoiCamBien(string cauNoi, CamBienHoi camBien)
    {
        var ket = HieuLenh.Hieu(cauNoi);
        Assert.NotNull(ket);
        Assert.Equal(HanhDongGiongNoi.HoiCamBien, ket!.HanhDong);
        Assert.Equal(camBien, ket.CamBien);
    }

    [Theory]
    [InlineData("mở cửa")]
    [InlineData("mở cửa chính")]
    public void MoCuaBangGiongNoi_BiTuChoi(string cauNoi)
    {
        var ket = HieuLenh.Hieu(cauNoi);
        Assert.NotNull(ket);
        Assert.Equal(HanhDongGiongNoi.TuChoiMoCua, ket!.HanhDong);
    }

    [Theory]
    [InlineData("xin chào")]
    [InlineData("")]
    [InlineData(null)]
    public void CauKhongHieu_TraVeNull(string? cauNoi) => Assert.Null(HieuLenh.Hieu(cauNoi));
}
