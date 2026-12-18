using SmartHome.Models;
using SmartHome.Services.Vision;

namespace SmartHome.Tests.Vision;

public class TheoDoiNhanDienTests
{
    private static readonly KetQuaSoKhop A = new(1, "a", 0.6f, true);
    private static readonly KetQuaSoKhop B = new(2, "b", 0.6f, true);
    private static readonly KetQuaSoKhop La = new(1, "a", 0.2f, false);

    private static TheoDoiNhanDien Tao() => new(3, 5);

    [Fact]
    public void CungMotNguoi_Du3Khung_NhanRa()
    {
        var t = Tao();
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(A));
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(A));
        Assert.Equal(TrangThaiNhanDien.NhanRa, t.CapNhat(A));
        Assert.Equal(TrangThaiNhanDien.NhanRa, t.CapNhat(A));
    }

    [Fact]
    public void DoiNguoiGiuaChung_DemLai()
    {
        var t = Tao();
        t.CapNhat(A);
        t.CapNhat(A);
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(B));
        t.CapNhat(B);
        Assert.Equal(TrangThaiNhanDien.NhanRa, t.CapNhat(B));
    }

    [Fact]
    public void KhungKhongKhop_DemLaiNguoiQuen()
    {
        var t = Tao();
        t.CapNhat(A);
        t.CapNhat(A);
        t.CapNhat(La);
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(A));
    }

    [Fact]
    public void MatMat_DemLai()
    {
        var t = Tao();
        t.CapNhat(A);
        t.CapNhat(A);
        Assert.Equal(TrangThaiNhanDien.KhongCoMat, t.CapNhat(null));
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(A));
    }

    [Fact]
    public void KhongKhopAi_Du5Khung_NguoiLa()
    {
        var t = Tao();
        for (int i = 0; i < 4; i++) Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(La));
        Assert.Equal(TrangThaiNhanDien.NguoiLa, t.CapNhat(La));
    }

    [Fact]
    public void NguoiLa_ThayMotKhungKhop_DemLaiNguoiLa()
    {
        var t = Tao();
        for (int i = 0; i < 4; i++) t.CapNhat(La);
        t.CapNhat(A);
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(La));
    }

    [Theory]
    [InlineData(LyDoKhongChon.SatNguoiKhac, TrangThaiNhanDien.SatNguoiKhac)]
    [InlineData(LyDoKhongChon.TrungHoSo, TrangThaiNhanDien.TrungHoSo)]
    public void KhongChacLaAi_Du3Khung_BaoRieng_KhongThanhNguoiLa(LyDoKhongChon lyDo, TrangThaiNhanDien mong)
    {
        var t = Tao();
        var kq = A with { Khop = false, LyDo = lyDo };
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(kq));
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(kq));
        for (int i = 0; i < 10; i++) Assert.Equal(mong, t.CapNhat(kq));
    }

    [Fact]
    public void ChenMotKhungKhongChac_DemLaiTuDau()
    {
        var t = Tao();
        t.CapNhat(A);
        t.CapNhat(A);
        t.CapNhat(A with { Khop = false, LyDo = LyDoKhongChon.SatNguoiKhac });
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(A));
        Assert.Equal(TrangThaiNhanDien.DangXet, t.CapNhat(A));
        Assert.Equal(TrangThaiNhanDien.NhanRa, t.CapNhat(A));
    }
}
