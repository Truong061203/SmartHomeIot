using SmartHome.Models;
using SmartHome.Services.Vision;

namespace SmartHome.Tests.Vision;

public class SoKhopTests
{
    private static MauKhuonMat Mau(int id, params float[] e) => new(id, $"nguoi{id}", true, e);

    [Fact]
    public void DoGiong_VoiChinhNo_Bang1()
    {
        float[] v = [0.3f, -0.4f, 0.5f];
        Assert.Equal(1f, SoKhop.DoGiong(v, v), 5);
    }

    [Fact]
    public void DoGiong_HaiVectorTrucGiao_Bang0()
    {
        Assert.Equal(0f, SoKhop.DoGiong([1, 0], [0, 1]), 5);
    }

    [Fact]
    public void DoGiong_KhacDoDai_NemLoi()
    {
        Assert.Throws<ArgumentException>(() => SoKhop.DoGiong([1, 0], [1, 0, 0]));
    }

    [Fact]
    public void ChuanHoaL2_RaDoDai1()
    {
        float[] v = [3, 4];
        SoKhop.ChuanHoaL2(v);
        Assert.Equal(0.6f, v[0], 5);
        Assert.Equal(0.8f, v[1], 5);
    }

    [Fact]
    public void TimNguoiGiongNhat_LayMauCaoNhatTrenNhieuAnh()
    {
        var mau = new[] { Mau(1, 0, 1), Mau(2, 0.6f, 0.8f), Mau(2, 1, 0) };
        var kq = SoKhop.TimNguoiGiongNhat([1, 0], mau, 0.5);
        Assert.Equal(2, kq.NguoiDungId);
        Assert.Equal(1f, kq.DoGiong, 5);
        Assert.True(kq.Khop);
    }

    [Fact]
    public void TimNguoiGiongNhat_DuoiNguong_KhongKhop()
    {
        var kq = SoKhop.TimNguoiGiongNhat([1, 0], [Mau(1, 0.6f, 0.8f)], 0.7);
        Assert.Equal(1, kq.NguoiDungId);
        Assert.False(kq.Khop);
    }

    [Fact]
    public void TimNguoiGiongNhat_KhongCoMau_KhongCoNguoi()
    {
        var kq = SoKhop.TimNguoiGiongNhat([1, 0], [], 0.5);
        Assert.Null(kq.NguoiDungId);
        Assert.False(kq.Khop);
    }
}
