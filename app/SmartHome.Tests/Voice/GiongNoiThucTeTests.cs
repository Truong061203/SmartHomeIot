using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class GiongNoiThucTeTests
{
    [Theory]
    [InlineData("Bật điện.", HanhDongGiongNoi.ThieuPhong, null)]
    [InlineData("Tôi muốn bật điện.", HanhDongGiongNoi.ThieuPhong, null)]
    [InlineData("bật đen phong khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("Bật đè hành phong khách.", HanhDongGiongNoi.ThieuPhong, null)]
    [InlineData("Bực đèn phòng khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("Bực đèn phong ngủ", HanhDongGiongNoi.Bat, ThietBi.DenPhongNgu)]
    [InlineData("Bất quạt", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    [InlineData("Bật quạt lên", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    [InlineData("Tất quạt", HanhDongGiongNoi.Tat, ThietBi.Quat)]
    [InlineData("Tác đèn hành lan", HanhDongGiongNoi.Tat, ThietBi.DenHanhLang)]
    [InlineData("Tắc đèn ngủ", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("Tôi muốn bật điện phòng khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    public void NhanDung(string cau, HanhDongGiongNoi hd, ThietBi? tb)
    {
        var kq = HieuLenh.Hieu(cau);
        Assert.Equal(hd, kq?.HanhDong);
        Assert.Equal(tb, kq?.ThietBi);
    }

    [Theory]
    [InlineData("Cảnh bật quạt")]
    [InlineData("Chỉnh bực quạt")]
    [InlineData("tất cả đèn")]
    [InlineData("tất cả quạt")]
    [InlineData("đừng bất quạt")]
    [InlineData("bực mình vì quạt")]
    [InlineData("bật quạt lên và tắt đèn ngủ")]
    [InlineData("bật đèn hành lang phòng khách")]
    [InlineData("không bật điện phòng khách")]
    [InlineData("bất quạt và mở cửa")]
    [InlineData("bật đèn ngủ và tivi")]
    public void KhongDieuKhien(string cau) =>
        Assert.False(HieuLenh.Hieu(cau)?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);

    [Fact]
    public void KhongNhanNhamTatCa()
    {
        Assert.True(HieuLenh.Hieu("Tắt tất cả đèn")?.TatCaDen);
        Assert.Equal(HanhDongGiongNoi.Bat, HieuLenh.Hieu("Bật tất cả đèn")?.HanhDong);
        Assert.Equal(CamBienHoi.Gas, HieuLenh.Hieu("Có khí ga không?")?.CamBien);
    }

    [Fact]
    public void NhieuNenDeu_KhongKichHoatVaDungSauCau()
    {
        var loc = new BoLocGiongNoi();
        var random = new Random(2);
        byte[] nen = new byte[32000];
        for (int i = 0; i < nen.Length; i += 2)
            BitConverter.TryWriteBytes(nen.AsSpan(i), (short)random.Next(-650, 651));
        loc.Them(nen);
        Assert.Empty(loc.LayMau());
        Assert.False(loc.NenDung);
        var noi = new byte[16000];
        for (int i = 0; i < noi.Length; i += 2)
            BitConverter.TryWriteBytes(noi.AsSpan(i), (short)random.Next(-4000, 4001));
        loc.Them(noi);
        loc.Them(nen);
        Assert.True(loc.NenDung);
        Assert.NotEmpty(loc.LayMau());
    }
}
