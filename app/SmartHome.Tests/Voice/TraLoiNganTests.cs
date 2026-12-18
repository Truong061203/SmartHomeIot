using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

// Biến thể câu trả lời ngắn chỉ được nhận khi app đang chờ trả lời
public class TraLoiNganTests
{
    private static readonly LenhGiongNoi HoiHanhLang = HieuLenh.Hieu("đèn hành lang")!;
    private static readonly LenhGiongNoi HoiQuat = HieuLenh.Hieu("quạt")!;
    private static readonly LenhGiongNoi HoiPhongBat = HieuLenh.Hieu("bật đèn")!;
    private static readonly LenhGiongNoi HoiPhongTat = HieuLenh.Hieu("tắt đèn")!;

    [Theory]
    [InlineData("bật", HanhDongGiongNoi.Bat)]
    [InlineData("Bật lên.", HanhDongGiongNoi.Bat)]
    [InlineData("bật lên đi", HanhDongGiongNoi.Bat)]
    [InlineData("bậc", HanhDongGiongNoi.Bat)]
    [InlineData("bất", HanhDongGiongNoi.Bat)]
    [InlineData("bực đi", HanhDongGiongNoi.Bat)]
    [InlineData("bật đèn lên", HanhDongGiongNoi.Bat)]
    [InlineData("tắt đi nhé", HanhDongGiongNoi.Tat)]
    [InlineData("tắt giúp tôi", HanhDongGiongNoi.Tat)]
    [InlineData("tắc", HanhDongGiongNoi.Tat)]
    [InlineData("tác đi", HanhDongGiongNoi.Tat)]
    [InlineData("tất", HanhDongGiongNoi.Tat)]
    [InlineData("tất đi", HanhDongGiongNoi.Tat)]
    [InlineData("tắt đèn", HanhDongGiongNoi.Tat)]
    public void HanhDongNgan(string cau, HanhDongGiongNoi hd)
    {
        Assert.Equal(new LenhGiongNoi(hd, ThietBi.DenHanhLang), HieuLenh.Hieu(cau, HoiHanhLang));
        // Cùng câu đó mà không có ngữ cảnh thì không bao giờ thành lệnh
        Assert.False(HieuLenh.Hieu(cau)?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
    }

    [Theory]
    [InlineData("phong cách", ThietBi.DenPhongKhach)]
    [InlineData("phong khách", ThietBi.DenPhongKhach)]
    [InlineData("ở phòng khách nhé", ThietBi.DenPhongKhach)]
    [InlineData("đèn phòng khách đi", ThietBi.DenPhongKhach)]
    [InlineData("bật phòng khách", ThietBi.DenPhongKhach)]
    [InlineData("phong ngủ", ThietBi.DenPhongNgu)]
    [InlineData("hành lan", ThietBi.DenHanhLang)]
    [InlineData("đến hành lang", ThietBi.DenHanhLang)]
    public void TenPhongNgan(string cau, ThietBi tb)
    {
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.Bat, tb), HieuLenh.Hieu(cau, HoiPhongBat));
        Assert.False(HieuLenh.Hieu(cau)?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
    }

    [Theory]
    [InlineData("hủy")]
    [InlineData("huỷ lệnh")]
    [InlineData("thôi")]
    [InlineData("thôi không cần")]
    [InlineData("không")]
    [InlineData("đừng bật")]
    [InlineData("không tắt")]
    [InlineData("bỏ qua đi")]
    public void Huy(string cau)
    {
        Assert.Equal(HanhDongGiongNoi.Huy, HieuLenh.Hieu(cau, HoiHanhLang)?.HanhDong);
        Assert.Equal(HanhDongGiongNoi.Huy, HieuLenh.Hieu(cau, HoiPhongTat)?.HanhDong);
        Assert.Null(HieuLenh.Hieu(cau));
    }

    [Theory]
    [InlineData("bật quạt", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    [InlineData("tắt đèn phòng ngủ", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("đèn phòng khách", HanhDongGiongNoi.ThieuHanhDong, ThietBi.DenPhongKhach)]
    [InlineData("nhiệt độ có cao không", HanhDongGiongNoi.HoiCamBien, null)]
    [InlineData("mở cửa", HanhDongGiongNoi.TuChoiMoCua, null)]
    [InlineData("không mở cửa phòng khách", HanhDongGiongNoi.TuChoiMoCua, null)]
    public void LenhMoiHieuNhuKhongCoNguCanh(string cau, HanhDongGiongNoi hd, ThietBi? tb)
    {
        var lenh = HieuLenh.Hieu(cau, HoiHanhLang);
        Assert.Equal(hd, lenh?.HanhDong);
        Assert.Equal(tb, lenh?.ThietBi);
        Assert.Equal(HieuLenh.Hieu(cau), lenh);
        Assert.False(new NguCanhGiongNoi(TimeProvider.System).NenHoiLai(HoiHanhLang, lenh));
    }

    // Đang hỏi quạt thì "tắt đèn" là câu khác, không phải trả lời; đang chờ phòng để bật thì "tắt" không đảo lệnh
    [Fact]
    public void KhongGhepSaiNguCanh()
    {
        Assert.Equal(HanhDongGiongNoi.ThieuPhong, HieuLenh.Hieu("tắt đèn", HoiQuat)?.HanhDong);
        Assert.Null(HieuLenh.Hieu("tắt phòng khách", HoiPhongBat));
        Assert.Null(HieuLenh.Hieu("tắt", HoiPhongBat));
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.Tat, ThietBi.DenPhongKhach),
            HieuLenh.Hieu("tắt đèn phòng khách", HoiPhongBat));
    }
}
