using SmartHome.Models;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class NguCanhGiongNoiTests
{
    private sealed class DongHo : TimeProvider
    {
        public long MiliGiay { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => MiliGiay;
    }

    [Theory]
    [InlineData("đền phong cách", "Tắt.", HanhDongGiongNoi.Tat, ThietBi.DenPhongKhach)]
    [InlineData("đèn hành lang", "tắt", HanhDongGiongNoi.Tat, ThietBi.DenHanhLang)]
    [InlineData("quạt", "BẬT", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    [InlineData("bật điện", "phòng khách", HanhDongGiongNoi.Bat, ThietBi.DenPhongKhach)]
    [InlineData("tắt đèn", "phòng ngủ", HanhDongGiongNoi.Tat, ThietBi.DenPhongNgu)]
    [InlineData("tôi muốn bật đèn", "hành lang", HanhDongGiongNoi.Bat, ThietBi.DenHanhLang)]
    [InlineData("đèn hành lang", "bật quạt", HanhDongGiongNoi.Bat, ThietBi.Quat)]
    public void TraLoiMotLan(string dau, string sau, HanhDongGiongNoi hd, ThietBi tb)
    {
        var clock = new DongHo();
        var ctx = new NguCanhGiongNoi(clock);
        var hoi = HieuLenh.Hieu(dau)!;
        Assert.True(hoi.HanhDong is HanhDongGiongNoi.ThieuPhong or HanhDongGiongNoi.ThieuHanhDong);
        ctx.SauKhiHoi(hoi);
        clock.MiliGiay = 7999;
        var luot = ctx.LayChoLuotGhi();
        clock.MiliGiay = 10500;
        Assert.Equal(new LenhGiongNoi(hd, tb), HieuLenh.Hieu(sau, luot));
        Assert.Null(ctx.LayChoLuotGhi());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("có")]
    [InlineData("không")]
    [InlineData("đừng bật")]
    [InlineData("bật hay tắt")]
    [InlineData("bệnh")]
    [InlineData("bật đèn xanh")]
    [InlineData("tất cả")]
    [InlineData("đừng mở")]
    [InlineData("mở cửa")]
    [InlineData("đến hành lang đang bật")]
    [InlineData("nhiệt độ bao nhiêu")]
    public void KhongTuDoanHoacGiuLai(string? cau)
    {
        var ctx = new NguCanhGiongNoi(new DongHo());
        ctx.SauKhiHoi(HieuLenh.Hieu("đèn hành lang")!);
        var lenh = HieuLenh.Hieu(cau, ctx.LayChoLuotGhi());
        Assert.False(lenh?.HanhDong is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat);
        Assert.Null(HieuLenh.Hieu("tắt", ctx.LayChoLuotGhi()));
    }

    [Fact]
    public void HetHanHoacRoiTrang()
    {
        var clock = new DongHo();
        var ctx = new NguCanhGiongNoi(clock);
        ctx.SauKhiHoi(HieuLenh.Hieu("quạt")!);
        clock.MiliGiay = 8000;
        Assert.Null(HieuLenh.Hieu("bật", ctx.LayChoLuotGhi()));
        ctx.SauKhiHoi(HieuLenh.Hieu("tắt đèn")!);
        ctx.Xoa();
        Assert.Null(HieuLenh.Hieu("phòng khách", ctx.LayChoLuotGhi()));
    }

    [Fact]
    public void KhongGanBatKhiChiNgheDen()
    {
        var ctx = new NguCanhGiongNoi(new DongHo());
        ctx.SauKhiHoi(HieuLenh.Hieu("đèn")!);
        Assert.Null(ctx.LayChoLuotGhi());
        ctx.SauKhiHoi(HieuLenh.Hieu("đèn phòng ngủ và quạt")!);
        Assert.Null(ctx.LayChoLuotGhi());
        ctx.SauKhiHoi(HieuLenh.Hieu("tất cả đèn")!);
        Assert.Equal(new LenhGiongNoi(HanhDongGiongNoi.Tat, TatCaDen:true),
            HieuLenh.Hieu("tắt",ctx.LayChoLuotGhi()));
    }
}
