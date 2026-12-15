using SmartHome.Models;
using SmartHome.Services.Vision;

namespace SmartHome.Tests.Vision;

public class ChonMatDangKyTests
{
    private static MatPhatHien Mat(float canh) => new(0, 0, canh, canh, 0.9f, new float[10]);

    [Fact]
    public void KhongCoMat_BaoKhongThay() =>
        Assert.Equal(KiemTraAnhMat.KhongThayMat, ChonMatDangKy.Xet([], 80).KetQua);

    [Fact]
    public void MotMatDuLon_Dat()
    {
        var (ketQua, mat) = ChonMatDangKy.Xet([Mat(150)], 80);
        Assert.Equal(KiemTraAnhMat.Dat, ketQua);
        Assert.NotNull(mat);
    }

    [Fact]
    public void MatNho_BaoQuaNho() =>
        Assert.Equal(KiemTraAnhMat.MatQuaNho, ChonMatDangKy.Xet([Mat(60)], 80).KetQua);

    [Fact]
    public void HaiMatDangKe_BaoNhieuMat() =>
        Assert.Equal(KiemTraAnhMat.NhieuMat, ChonMatDangKy.Xet([Mat(150), Mat(90)], 80).KetQua);

    [Fact]
    public void MatPhuRatNho_BoQua_LayMatLon()
    {
        var (ketQua, mat) = ChonMatDangKy.Xet([Mat(20), Mat(150)], 80);
        Assert.Equal(KiemTraAnhMat.Dat, ketQua);
        Assert.Equal(150, mat!.Rong);
    }
}
