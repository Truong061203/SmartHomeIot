using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Mqtt;
using Xunit;

namespace SmartHome.Tests.Helpers;

public class CaiDatTests
{
    [Theory]
    [InlineData("", "1234", "1234", false)]
    [InlineData("0000", "12", "12", false)]
    [InlineData("0000", "12ab", "12ab", false)]
    [InlineData("0000", "0000", "0000", false)]
    [InlineData("0000", "1234", "9999", false)]
    [InlineData("0000", "1234", "1234", true)]
    public void KiemPin(string cu, string moi, string lai, bool hopLe) =>
        Assert.Equal(hopLe, KiemTraPin.Kiem(cu, moi, lai) is null);

    [Fact]
    public void DichKetQua_MaLa_VanCoThongBao() =>
        Assert.Contains("XYZ", KiemTraPin.DichKetQua("XYZ"));

    [Fact]
    public void LenhDoiPin_ChuaDuTruong()
    {
        var s = MqttPayload.TaoLenhDoiPin("1111", "2222", "admin", 100);
        Assert.Contains("\"loai\":\"CUA\"", s);
        Assert.Contains("\"old\":\"1111\"", s);
        Assert.Contains("\"new\":\"2222\"", s);
        Assert.Contains("\"ts\":100", s);
    }

    [Fact]
    public void ThamSo_ApDung_GhiVaoCauHinh()
    {
        var nd = new CauHinhNhanDien();
        var cam = new CauHinhCamera();
        var t = new ThamSoHeThong { Nguong = 0.6, SoKhungLienTiep = 4, NghiGiay = 20, FpsNhanDien = 8 };
        t.ApDung(nd, cam);
        Assert.Equal(0.6, nd.Nguong, 3);
        Assert.Equal(4, nd.SoKhungLienTiep);
        Assert.Equal(20, nd.ChoGiay);
        Assert.Equal(8, cam.FpsNhanDien);
    }
}

public class TrungMatTests
{
    private static SmartHome.Models.MauKhuonMat Mau(int id, params float[] e) => new(id, "u" + id, true, e, "Người " + id);

    [Fact]
    public void TimTrung_BoQuaChinhMinh_VaChiBatKhiDuNguong()
    {
        var mau = new[] { Mau(1, 1, 0), Mau(2, 0, 1) };
        Assert.Null(SmartHome.Services.Vision.SoKhop.TimTrung([1, 0], mau, 1, 0.75));
        Assert.Equal(2, SmartHome.Services.Vision.SoKhop.TimTrung([0, 1], mau, 1, 0.75)!.NguoiDungId);
        Assert.Null(SmartHome.Services.Vision.SoKhop.TimTrung([1, 0], mau, 3, 1.5));
    }

    [Fact]
    public void TheoDoi_DoiSoKhungKhiDangChay()
    {
        var td = new SmartHome.Services.Vision.TheoDoiNhanDien(3, 10);
        var khop = new SmartHome.Models.KetQuaSoKhop(1, "a", 0.9f, true);
        td.SoKhungLienTiep = 1;
        Assert.Equal(SmartHome.Models.TrangThaiNhanDien.NhanRa, td.CapNhat(khop));
    }
}
