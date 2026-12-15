using SmartHome.Models;
using SmartHome.Services.DieuPhoi;

namespace SmartHome.Tests.DieuPhoi;

public class QuyTacMoCuaTests
{
    private static YeuCauMoCua YeuCau(bool duocMo = true, NguonLenh nguon = NguonLenh.Face) =>
        new(1, "truong", duocMo, nguon);

    [Fact]
    public void DuQuyen_CoKetNoi_NgoaiThoiGianCho_DuocGui() =>
        Assert.Null(QuyTacMoCua.KiemTraTruocKhiGui(YeuCau(), trongThoiGianCho: false, coKetNoi: true));

    [Fact]
    public void KhongCoQuyen_BiChanTruocCaKetNoi() =>
        Assert.Equal(KetQuaMoCua.KhongCoQuyen,
            QuyTacMoCua.KiemTraTruocKhiGui(YeuCau(duocMo: false), trongThoiGianCho: true, coKetNoi: false));

    [Fact]
    public void MatTrongThoiGianCho_ChoLai() =>
        Assert.Equal(KetQuaMoCua.ChoLai, QuyTacMoCua.KiemTraTruocKhiGui(YeuCau(), true, true));

    [Fact]
    public void NutBamKhongBiThoiGianChoCuaMat() =>
        Assert.Null(QuyTacMoCua.KiemTraTruocKhiGui(YeuCau(nguon: NguonLenh.Button), true, true));

    [Fact]
    public void MatKetNoi_BiChan() =>
        Assert.Equal(KetQuaMoCua.MatKetNoi, QuyTacMoCua.KiemTraTruocKhiGui(YeuCau(), false, false));

    [Theory]
    [InlineData("OK", KetQuaMoCua.DaMo)]
    [InlineData("DANG_MO", KetQuaMoCua.DaMo)]
    [InlineData("KHOA_TAM", KetQuaMoCua.Esp32TuChoi)]
    [InlineData("TRE", KetQuaMoCua.Esp32TuChoi)]
    [InlineData("LENH_SAI", KetQuaMoCua.Esp32TuChoi)]
    public void DocMaEsp32(string ma, KetQuaMoCua mongDoi) => Assert.Equal(mongDoi, QuyTacMoCua.TuMaEsp32(ma));

    [Fact]
    public void PhanHoiKhopTheoByBiCat24KyTu()
    {
        string dai = new('a', 30);
        Assert.True(QuyTacMoCua.LaPhanHoiCua(dai, new string('a', 24)));
        Assert.True(QuyTacMoCua.LaPhanHoiCua("truong", "truong"));
        Assert.False(QuyTacMoCua.LaPhanHoiCua("truong", "admin"));
    }

    [Theory]
    [InlineData(KetQuaMoCua.DaMo, KetQuaLenh.Ok, null)]
    [InlineData(KetQuaMoCua.KhongCoQuyen, KetQuaLenh.Chan, "KHONG_QUYEN")]
    [InlineData(KetQuaMoCua.MatKetNoi, KetQuaLenh.Chan, "MAT_KET_NOI")]
    [InlineData(KetQuaMoCua.KhongPhanHoi, KetQuaLenh.KhongPhanHoi, null)]
    public void GhiNhatKyTheoKetQua(KetQuaMoCua kq, KetQuaLenh lenh, string? lyDo) =>
        Assert.Equal((lenh, lyDo), QuyTacMoCua.VaoNhatKy(new PhanHoiMoCua(kq)));

    [Fact]
    public void Esp32TuChoi_LyDoLaMaEsp32() =>
        Assert.Equal((KetQuaLenh.Chan, "KHOA_TAM"),
            QuyTacMoCua.VaoNhatKy(new PhanHoiMoCua(KetQuaMoCua.Esp32TuChoi, "KHOA_TAM")));
}
