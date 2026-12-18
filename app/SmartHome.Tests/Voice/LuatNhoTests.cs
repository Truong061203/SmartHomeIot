using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

// Ba luật thêm sau lần thử mic 17/12: câu nghe giống "quạt", từ đệm cuối câu, câu đảo
public class LuatNhoTests
{
    [Theory]
    [InlineData("qua")]
    [InlineData("Bật qua.")]
    [InlineData("vượt qua")]
    [InlineData("vượt quá")]
    [InlineData("phát quà")]
    [InlineData("tắt qua đi nhé")]
    [InlineData("Bạn ơi bật qua giúp mình")]
    public void NgheGiongQuatThiChiHoi(string cau)
    {
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.ThieuHanhDong, ThietBi.Quat), HieuLenh.Hieu(cau));
        // Đang chờ trả lời thì coi là nghe không rõ, để app chỉ hỏi lại đúng một lần
        foreach (var hoi in new[] { "quạt", "bật đèn", "đèn hành lang" })
            Assert.Null(HieuLenh.Hieu(cau, HieuLenh.Hieu(hoi)));
    }

    [Theory]
    [InlineData("bỏ qua")]
    [InlineData("đừng bật qua")]
    [InlineData("không bật qua")]
    [InlineData("bật qua?")]
    [InlineData("hôm qua")]
    [InlineData("bật qua kênh khác")]
    [InlineData("vượt qua khó khăn")]
    [InlineData("mẹ à bật qua")]
    [InlineData("đi qua đi")]
    public void KhongHoiKhiChiChuaTuGiong(string cau) => Assert.Null(HieuLenh.Hieu(cau));

    [Theory]
    [InlineData("Tắt quạt này", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("tắt cái quạt đó đi", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("bật quạt luôn nhé", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    [InlineData("tắt luôn cái quạt nhé", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("bật đèn phòng khách cái", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("tắt đèn phòng ngủ này giúp mình", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("quạt tắt đi nhé", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("quạt này tắt luôn đi", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("đèn hành lang bật giúp mình", HanhDongGiongNoi.Bat, ThietBi.DenHanhLang)]
    [InlineData("Bạn ơi cái đèn ở phòng ngủ tắt giùm em với", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("đèn phòng khách bật lên", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("đèn phòng khách mở lên nhé", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    public void NhanTuDemVaCauDao(string cau, HanhDongGiongNoi hd, ThietBi tb)
    {
        // Câu đầy đủ luôn thắng câu đang hỏi dở
        foreach (var hoi in new[] { null, HieuLenh.Hieu("đèn hành lang"), HieuLenh.Hieu("quạt"),
            HieuLenh.Hieu("bật đèn"), HieuLenh.Hieu("tắt đèn") })
            Assert.Equal(new LenhGiongNoi(hd, tb), HieuLenh.Hieu(cau, hoi));
    }

    [Fact]
    public void CauDaoThieuPhongHoacCaNhom()
    {
        Assert.Equal(HanhDongGiongNoi.Tat, HieuLenh.Hieu("đèn tắt đi")?.HanhDongChoPhong);
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.Tat, TatCaDen: true), HieuLenh.Hieu("tất cả đèn tắt đi nhé"));
        Assert.Equal(HanhDongGiongNoi.ChuaHoTro, HieuLenh.Hieu("đèn ngoài sân bật lên")?.HanhDong);
    }

    [Theory]
    [InlineData("quạt bật")]
    [InlineData("quạt bật rồi")]
    [InlineData("quạt tắt đi rồi")]
    [InlineData("quạt tắt lên")]
    [InlineData("quạt bật luôn")]
    [InlineData("quạt luôn bật")]
    [InlineData("đèn phòng khách bật suốt ngày")]
    [InlineData("đèn phòng khách tắt đi lúc mười giờ")]
    [InlineData("quạt đừng tắt đi nhé")]
    [InlineData("quạt không tắt đi")]
    [InlineData("quạt ai tắt đi")]
    [InlineData("quạt tắt đi?")]
    [InlineData("quạt lát nữa tắt đi nhé")]
    [InlineData("mười phút nữa quạt tắt đi")]
    [InlineData("tắt quạt này à")]
    [InlineData("tắt quạt này lúc mười giờ")]
    [InlineData("tivi tắt đi nhé")]
    [InlineData("quạt và tivi tắt đi nhé")]
    [InlineData("quạt bật lên rồi tắt đi")]
    [InlineData("mở cửa này đi")]
    [InlineData("mở luôn cửa")]
    [InlineData("cửa mở đi")]
    [InlineData("quạt và cửa mở giúp mình")]
    public void KhongThanhLenh(string cau)
    {
        foreach (var hoi in new[] { null, HieuLenh.Hieu("đèn hành lang"), HieuLenh.Hieu("quạt"),
            HieuLenh.Hieu("bật đèn"), HieuLenh.Hieu("tắt đèn") })
        {
            var kq = HieuLenh.Hieu(cau, hoi);
            Assert.False(kq?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat, $"{cau} | {hoi} => {kq}");
            if (cau.Contains("cửa", StringComparison.Ordinal)) Assert.Equal(HanhDongGiongNoi.TuChoiMoCua, kq?.HanhDong);
        }
    }
}
