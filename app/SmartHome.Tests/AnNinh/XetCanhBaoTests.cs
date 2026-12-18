using SmartHome.Services.AnNinh;

namespace SmartHome.Tests.AnNinh;

public class XetCanhBaoTests
{
    private readonly XetCanhBao _xet = new(TimeSpan.FromSeconds(30));

    private static TimeSpan Giay(int s) => TimeSpan.FromSeconds(s);

    [Fact]
    public void Gas_BaoMotLanKhiSangCanhBao_HetKhiRoi()
    {
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetGas(null));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetGas("AN_TOAN"));
        Assert.Equal(KetQuaXet.BatDau, _xet.XetGas("CANH_BAO"));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetGas("CANH_BAO"));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetGas(null));
        Assert.Equal(KetQuaXet.KetThuc, _xet.XetGas("THONG_GIO"));
        Assert.Equal(KetQuaXet.BatDau, _xet.XetGas("CANH_BAO"));
    }

    [Fact]
    public void Gas_DangCanhBaoTuLucMoApp_VanBao() => Assert.Equal(KetQuaXet.BatDau, _xet.XetGas("CANH_BAO"));

    [Fact]
    public void Offline_ChuaTungOnline_KhongBao()
    {
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(0)));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(300)));
    }

    [Fact]
    public void Offline_Du30Giay_BaoMotLan_OnlineLaiThiHet()
    {
        _xet.XetOffline(true, Giay(0));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(10)));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(39)));
        Assert.Equal(KetQuaXet.BatDau, _xet.XetOffline(false, Giay(40)));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(200)));
        Assert.Equal(KetQuaXet.KetThuc, _xet.XetOffline(true, Giay(201)));
    }

    [Fact]
    public void Offline_RotNganRoiCoLai_TinhGioLaiTuDau()
    {
        _xet.XetOffline(true, Giay(0));
        _xet.XetOffline(false, Giay(1));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(true, Giay(20)));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(21)));
        Assert.Equal(KetQuaXet.KhongDoi, _xet.XetOffline(false, Giay(50)));
        Assert.Equal(KetQuaXet.BatDau, _xet.XetOffline(false, Giay(51)));
    }
}
