using SmartHome.Models;
using SmartHome.Services.Security;

namespace SmartHome.Tests.Security;

public class PhanQuyenTests
{
    [Theory]
    [InlineData(VaiTro.Admin, ThietBi.DenPhongKhach, true)]
    [InlineData(VaiTro.Admin, ThietBi.DenPhongNgu, true)]
    [InlineData(VaiTro.Admin, ThietBi.DenHanhLang, true)]
    [InlineData(VaiTro.Admin, ThietBi.Quat, true)]
    [InlineData(VaiTro.Admin, ThietBi.Cua, true)]
    [InlineData(VaiTro.ThanhVien, ThietBi.DenPhongKhach, true)]
    [InlineData(VaiTro.ThanhVien, ThietBi.DenPhongNgu, true)]
    [InlineData(VaiTro.ThanhVien, ThietBi.DenHanhLang, true)]
    [InlineData(VaiTro.ThanhVien, ThietBi.Quat, true)]
    [InlineData(VaiTro.ThanhVien, ThietBi.Cua, true)]
    [InlineData(VaiTro.Khach, ThietBi.DenPhongKhach, true)]
    [InlineData(VaiTro.Khach, ThietBi.DenPhongNgu, true)]
    [InlineData(VaiTro.Khach, ThietBi.DenHanhLang, true)]
    [InlineData(VaiTro.Khach, ThietBi.Quat, true)]
    [InlineData(VaiTro.Khach, ThietBi.Cua, false)]
    public void DuocDieuKhien_DungBang(VaiTro vaiTro, ThietBi thietBi, bool mongDoi)
    {
        Assert.Equal(mongDoi, PhanQuyen.DuocDieuKhien(vaiTro, thietBi));
    }

    [Theory]
    [InlineData(VaiTro.Admin, true)]
    [InlineData(VaiTro.ThanhVien, true)]
    [InlineData(VaiTro.Khach, false)]
    public void DuocMoCuaTuApp_DungBang(VaiTro vaiTro, bool mongDoi)
    {
        Assert.Equal(mongDoi, PhanQuyen.DuocMoCuaTuApp(vaiTro));
    }

    [Theory]
    [InlineData(VaiTro.Admin, true)]
    [InlineData(VaiTro.ThanhVien, false)]
    [InlineData(VaiTro.Khach, false)]
    public void XemLichSuTatCa_ChiAdmin(VaiTro vaiTro, bool mongDoi)
    {
        Assert.Equal(mongDoi, PhanQuyen.XemLichSuTatCa(vaiTro));
    }

    [Theory]
    [InlineData(MaTrang.TongQuan, true, true, true)]
    [InlineData(MaTrang.ThietBiCua, true, true, true)]
    [InlineData(MaTrang.Camera, true, false, false)]
    [InlineData(MaTrang.ThanhVien, true, false, false)]
    [InlineData(MaTrang.GiongNoi, true, true, false)]
    [InlineData(MaTrang.LichSu, true, true, false)]
    [InlineData(MaTrang.KetNoi, true, false, false)]
    [InlineData(MaTrang.CaiDat, true, false, false)]
    public void ThayMenu_DungBang(string maTrang, bool admin, bool thanhVien, bool khach)
    {
        Assert.Equal(admin, PhanQuyen.ThayMenu(VaiTro.Admin, maTrang));
        Assert.Equal(thanhVien, PhanQuyen.ThayMenu(VaiTro.ThanhVien, maTrang));
        Assert.Equal(khach, PhanQuyen.ThayMenu(VaiTro.Khach, maTrang));
    }
}
