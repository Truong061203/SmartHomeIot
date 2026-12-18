using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class YDinhTests
{
    [Theory]
    [InlineData("Mày bật giúp tao cái đèn phòng khách", ThietBi.DenPhongKhach)]
    [InlineData("Mày bật giúp tao cái đèn phòng ngủ", ThietBi.DenPhongNgu)]
    [InlineData("Ê mày ơi bật giúp tao cái đèn ở trong phòng khách lên với", ThietBi.DenPhongKhach)]
    [InlineData("Chào bạn bật chiếc quạt hộ mình nhé", ThietBi.Quat)]
    [InlineData("Bạn ơi bật hộ tớ bóng đèn hành lang với", ThietBi.DenHanhLang)]
    public void BoLoiGoiNhungGiuDungDich(string cau, ThietBi tb) =>
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.Bat, tb), HieuLenh.Hieu(cau));

    [Theory]
    [InlineData("Quạt có đang bật không cô", ThietBi.Quat)]
    [InlineData("Cô ơi cho tôi hỏi cái quạt có đang bật không cô?", ThietBi.Quat)]
    [InlineData("Bạn ơi cái đèn phòng khách đang bật hay tắt", ThietBi.DenPhongKhach)]
    public void ChiDocTrangThai(string cau, ThietBi tb) =>
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.HoiTrangThai, tb), HieuLenh.Hieu(cau, HieuLenh.Hieu("bật đèn")));

    [Fact]
    public void TuKhoaVaLoiChao()
    {
        Assert.Equal(HanhDongGiongNoi.Bat, HieuLenh.Hieu("xin chào tôi muốn bật điện")?.HanhDongChoPhong);
        Assert.Equal(CamBienHoi.Gas, HieuLenh.Hieu("có gat bao nhiêu")?.CamBien);
        Assert.Null(HieuLenh.Hieu("gat"));
        Assert.Null(HieuLenh.Hieu("quạt điện ở sân bay"));
    }

    [Theory]
    [InlineData("tắt đèn ngoài sân")]
    [InlineData("đèn ngoài sân đang bật không")]
    [InlineData("bật cái đèn nhà vệ sinh")]
    [InlineData("vệ sinh")]
    [InlineData("ngoài sân")]
    public void BaoViTriKhongCo(string cau) =>
        Assert.Equal(HanhDongGiongNoi.ChuaHoTro, HieuLenh.Hieu(cau, HieuLenh.Hieu("tắt đèn"))?.HanhDong);

    [Fact]
    public void DoiViTriLoiNhoKhongLamDoiDenHoacKeThuaLenhCu()
    {
        LenhGiongNoi?[] cho = [null, HieuLenh.Hieu("đèn hành lang"), HieuLenh.Hieu("quạt"),
            HieuLenh.Hieu("tắt đèn"), HieuLenh.Hieu("đèn có đang bật không")];
        foreach (var (phong, tb) in new[] { ("phòng khách", ThietBi.DenPhongKhach),
            ("phòng ngủ", ThietBi.DenPhongNgu), ("hành lang", ThietBi.DenHanhLang) })
        foreach (var (tu, hd) in new[] { ("bật", HanhDongGiongNoi.Bat), ("tắt", HanhDongGiongNoi.Tat) })
        foreach (var cau in new[] { $"giúp tôi {tu} đèn {phong}", $"{tu} giúp tôi cái đèn ở {phong}",
            $"{tu} đèn {phong} giúp tôi nhé" })
        foreach (var ctx in cho)
            Assert.Equal(new LenhGiongNoi(hd, tb), HieuLenh.Hieu(cau, ctx));
    }

    [Fact]
    public void KhongGuiNeuPhuDinhDieuKienHoiHoacThuaDich()
    {
        string[] mau = ["đừng {0}", "không {0}", "chưa muốn {0}", "khỏi {0}", "nếu nóng thì {0}",
            "lát nữa {0}", "khi về nhà nhớ {0}", "ai vừa {0}", "ai bảo {0}", "có nên {0}",
            "bạn đã {0} chưa", "{0}?", "{0} hay không", "{0} hoặc quạt", "{0} và tivi", "{0} và mở cửa",
            "{0} và đèn ngoài sân", "thử nói {0}", "xin chào đừng {0}", "bỏ qua {0}"];
        LenhGiongNoi?[] cho = [null, HieuLenh.Hieu("đèn hành lang"), HieuLenh.Hieu("quạt"),
            HieuLenh.Hieu("tắt đèn"), HieuLenh.Hieu("đèn có đang bật không")];
        foreach (var hd in new[] { "bật", "tắt", "mở" })
        foreach (var ten in new[] { "quạt", "đèn phòng khách", "đèn phòng ngủ", "đèn hành lang", "tất cả đèn" })
        foreach (var khung in mau)
        foreach (var ctx in cho)
        {
            string cau = khung.Replace("{0}", $"{hd} {ten}", StringComparison.Ordinal);
            var ketQua = HieuLenh.Hieu(cau, ctx);
            Assert.False(ketQua?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat, $"{cau} | {ctx} => {ketQua}");
        }
    }

    [Theory]
    [InlineData("ăn phòng khách")]
    [InlineData("xin chào tôi muốn bệnh viện phòng ngủ")]
    [InlineData("mẹ à bật qua")]
    [InlineData("vượt quá")]
    [InlineData("không thích")]
    [InlineData("bật đèn hành lang và đèn phòng ngủ hay phòng khách")]
    [InlineData("đèn không ngủ")]
    public void KhongDoanKhiThieuThongTin(string cau)
    {
        var kq = HieuLenh.Hieu(cau, HieuLenh.Hieu("bật đèn"));
        Assert.False(kq?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
    }
}
