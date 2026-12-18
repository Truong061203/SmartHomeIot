using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class TuKhoaGiongNoiTests
{
    [Theory]
    [InlineData("Độ ấm bao nhiêu?", CamBienHoi.DoAm)]
    [InlineData("Độ ẩm trong nhà", CamBienHoi.DoAm)]
    [InlineData("Không khí có ẩm không?", CamBienHoi.DoAm)]
    [InlineData("Trong nhà nóng không", CamBienHoi.NhietDo)]
    [InlineData("Phòng có nóng không", CamBienHoi.NhietDo)]
    [InlineData("Bây giờ bao nhiêu độ rồi", CamBienHoi.NhietDo)]
    [InlineData("Thế có ga không?", CamBienHoi.Gas)]
    [InlineData("Có ga không", CamBienHoi.Gas)]
    [InlineData("Có rò rỉ gas không?", CamBienHoi.Gas)]
    [InlineData("Nhà mình có ga không vậy?", CamBienHoi.Gas)]
    [InlineData("Nồng độ khí ga bao nhiêu", CamBienHoi.Gas)]
    public void NhanDungCamBien(string cau, CamBienHoi camBien)
    {
        var hoi = new LenhGiongNoi(HanhDongGiongNoi.HoiCamBien, CamBien: camBien);
        Assert.Equal(hoi, HieuLenh.Hieu(cau));
        Assert.Equal(hoi, HieuLenh.Hieu(cau, HieuLenh.Hieu("đèn hành lang")));
    }

    [Theory]
    [InlineData("Bạn bật giúp mình cái đèn ở phòng khách lên với", ThietBi.DenPhongKhach, HanhDongGiongNoi.Bat)]
    [InlineData("Bạn ơi tắt giùm tôi cái quạt với nhé", ThietBi.Quat, HanhDongGiongNoi.Tat)]
    [InlineData("Làm ơn bạn bật bóng đèn trong phòng ngủ", ThietBi.DenPhongNgu, HanhDongGiongNoi.Bat)]
    [InlineData("Tắt cái đèn ở hành lang đi ạ", ThietBi.DenHanhLang, HanhDongGiongNoi.Tat)]
    [InlineData("Bật quạt ở phòng khách", ThietBi.Quat, HanhDongGiongNoi.Bat)]
    public void TachTenVaViTri(string cau, ThietBi tb, HanhDongGiongNoi hd) =>
        Assert.Equal(new LenhGiongNoi(hd, tb), HieuLenh.Hieu(cau));

    [Theory]
    [InlineData("Đèn hành lang đang bật hay tắt?", ThietBi.DenHanhLang)]
    [InlineData("Quạt đang bật không", ThietBi.Quat)]
    [InlineData("Đèn phòng khách tắt chưa", ThietBi.DenPhongKhach)]
    [InlineData("Cho tôi hỏi đèn phòng ngủ có đang bật không", ThietBi.DenPhongNgu)]
    public void ChiHoiTrangThai(string cau, ThietBi tb) =>
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.HoiTrangThai, tb), HieuLenh.Hieu(cau));

    [Theory]
    [InlineData("đi ra nhà ga")]
    [InlineData("nước ngọt có ga không")]
    [InlineData("ga tàu")]
    [InlineData("quan trọng")]
    [InlineData("alô một hai ba bốn a lô")]
    [InlineData("có")]
    [InlineData("độ ấm của chăn")]
    [InlineData("bật đèn không ngủ")]
    public void KhongGanNhamTuKhoa(string cau) => Assert.Null(HieuLenh.Hieu(cau));

    [Theory]
    [InlineData("Bạn đừng bật cái đèn phòng khách")]
    [InlineData("Bạn có thể bật quạt không")]
    [InlineData("Tôi chưa muốn bật quạt")]
    [InlineData("Tắt đèn phòng khách và mở cửa")]
    [InlineData("Nhiệt độ bao nhiêu và bật quạt")]
    [InlineData("Bạn bật quạt hoặc tắt đèn")]
    [InlineData("Bật quạt và cái tivi với")]
    [InlineData("Bật đèn phòng khách hay phòng ngủ")]
    [InlineData("Quạt đang bật hay tắt đèn")]
    [InlineData("Hủy bật quạt")]
    [InlineData("Mở cửa")]
    public void KhongDieuKhienKeCaKhiDangHoi(string cau)
    {
        foreach (var hoi in new[] { null, HieuLenh.Hieu("quạt"), HieuLenh.Hieu("bật đèn") })
            Assert.False(HieuLenh.Hieu(cau, hoi)?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
    }

    [Fact]
    public void ChiGoiYDenKhiThieuSang()
    {
        var hoi = HieuLenh.Hieu("phòng khách tối quá");
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.ThieuHanhDong, ThietBi.DenPhongKhach), hoi);
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach), HieuLenh.Hieu("bật", hoi));
    }

    [Theory]
    [InlineData("phòng khách và quạt")]
    [InlineData("đèn phòng ngủ và quạt")]
    [InlineData("tất cả đèn")]
    public void KhongMoRongLenhKhiChiChoTenPhong(string cau)
    {
        var lenh = HieuLenh.Hieu(cau, HieuLenh.Hieu("bật đèn"));
        Assert.False(lenh?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
    }

    [Fact]
    public void KhongChonNgauNhienMotCamBien() =>
        Assert.Equal(HanhDongGiongNoi.NhieuLenh, HieuLenh.Hieu("nhiệt độ và độ ẩm bao nhiêu")?.HanhDong);
}
