using Microsoft.Extensions.Configuration;
using SmartHome.Models;
using SmartHome.Services.CauHinh;

namespace SmartHome.Tests.CauHinh;

public class DocCauHinhTests
{
    private static CauHinhDoc Doc(params (string Khoa, string GiaTri)[] muc) =>
        DocCauHinh.Doc(new ConfigurationBuilder()
            .AddInMemoryCollection(muc.Select(m => new KeyValuePair<string, string?>(m.Khoa, m.GiaTri)))
            .Build());

    [Fact]
    public void GiaTriHopLe_GiuNguyen_KhongLoi()
    {
        var kq = Doc(("NhanDien:Nguong", "0.5"), ("NhanDien:SoKhungLienTiep", "4"), ("Mqtt:BrokerIp", "192.168.1.10"),
            ("Mqtt:Port", "1884"), ("DieuPhoi:CheDoMock", "true"), ("Camera:FpsHienThi", "25"),
            ("KhoaMatKhau:SoLanSaiToiDa", "0"), ("Serilog:MinimumLevel:Default", "debug"));

        Assert.Empty(kq.Loi);
        Assert.Equal(0.5, kq.NhanDien.Nguong);
        Assert.Equal(4, kq.NhanDien.SoKhungLienTiep);
        Assert.Equal("192.168.1.10", kq.Mqtt.BrokerIp);
        Assert.Equal(1884, kq.Mqtt.Port);
        Assert.True(kq.Chung.CheDoMock);
        Assert.Equal(25, kq.Camera.FpsHienThi);
        Assert.Equal(0, kq.KhoaMatKhau.SoLanSaiToiDa);
        Assert.Equal("Debug", kq.Chung.MucLog);
    }

    [Fact]
    public void ThieuKhoa_DungMacDinh_KhongLoi()
    {
        var kq = Doc();

        Assert.Empty(kq.Loi);
        Assert.Equal(new CauHinhNhanDien().Nguong, kq.NhanDien.Nguong);
        Assert.Equal(new CauHinhMqtt().Port, kq.Mqtt.Port);
        Assert.False(kq.Chung.CheDoMock);
        Assert.Equal("Information", kq.Chung.MucLog);
    }

    [Theory]
    [InlineData("NhanDien:Nguong", "5")]
    [InlineData("NhanDien:Nguong", "abc")]
    [InlineData("NhanDien:Nguong", "0,5")] // dau phay kieu Viet khong hop le trong JSON
    [InlineData("NhanDien:SoKhungLienTiep", "0")]
    [InlineData("NhanDien:SoKhungLienTiep", "2.5")]
    [InlineData("Mqtt:Port", "70000")]
    [InlineData("Mqtt:BrokerIp", "192.168..1")]
    [InlineData("Mqtt:BrokerIp", "")]
    [InlineData("Mqtt:ClientId", "co khoang trang")]
    [InlineData("Mqtt:ChoPhanHoiMs", "-1")]
    [InlineData("DieuPhoi:CheDoMock", "abc")]
    [InlineData("BoQuaDangNhap", "1")]
    [InlineData("Camera:Rong", "99999")]
    [InlineData("KhoaMatKhau:GiayKhoa", "0")]
    [InlineData("Serilog:MinimumLevel:Default", "Loud")]
    [InlineData("Serilog:MinimumLevel:Default", "7")]
    [InlineData("DuLieu:ThuMucGoc", "  ")]
    public void GiaTriSai_DungMacDinh_CoLoi(string khoa, string giaTri)
    {
        var macDinh = Doc();
        var kq = Doc((khoa, giaTri));

        var loi = Assert.Single(kq.Loi);
        Assert.Equal(khoa, loi.Khoa);
        Assert.Equal(giaTri, loi.GiaTri);
        Assert.Equivalent(macDinh.NhanDien, kq.NhanDien);
        Assert.Equivalent(macDinh.Mqtt, kq.Mqtt);
        Assert.Equivalent(macDinh.Chung, kq.Chung);
        Assert.Equivalent(macDinh.Camera, kq.Camera);
        Assert.Equivalent(macDinh.KhoaMatKhau, kq.KhoaMatKhau);
    }

    [Fact]
    public void MotTruongSai_CacTruongKhacVanApDung()
    {
        var kq = Doc(("NhanDien:Nguong", "9"), ("NhanDien:ChoGiay", "20"), ("Mqtt:Port", "x"), ("Mqtt:BrokerIp", "nha-may"));

        Assert.Equal(2, kq.Loi.Count);
        Assert.Equal(0.45, kq.NhanDien.Nguong);
        Assert.Equal(20, kq.NhanDien.ChoGiay);
        Assert.Equal(1883, kq.Mqtt.Port);
        Assert.Equal("nha-may", kq.Mqtt.BrokerIp);
    }

    [Fact]
    public void LoiGhiRoMacDinhDaDung()
    {
        var loi = Assert.Single(Doc(("Mqtt:Port", "70000")).Loi);
        Assert.Equal("1883", loi.MacDinh);
        Assert.Contains("65535", loi.ChoPhep);
    }

    [Fact]
    public void MucLogRiengSai_BoQuaMucDo()
    {
        var kq = Doc(("Serilog:MinimumLevel:Override:Microsoft", "Warning"), ("Serilog:MinimumLevel:Override:X", "sai"));

        Assert.Single(kq.Loi);
        Assert.Single(kq.MucLogRieng);
        Assert.Equal(Serilog.Events.LogEventLevel.Warning, kq.MucLogRieng["Microsoft"]);
    }

    [Fact]
    public void Chep_ThayGiaTriTrenDoiTuongDangChay()
    {
        var dangChay = new CauHinhNhanDien();
        var giuThamChieu = dangChay;
        DocCauHinh.Chep(new CauHinhNhanDien { Nguong = 0.6, ChoGiay = 3 }, dangChay);

        Assert.Same(giuThamChieu, dangChay);
        Assert.Equal(0.6, dangChay.Nguong);
        Assert.Equal(3, dangChay.ChoGiay);
    }

    [Fact]
    public void CanMoLai_ChiBaoTruongDocLucMoApp()
    {
        var cu = Doc();
        Assert.Empty(DocCauHinh.CanMoLai(cu, Doc(("NhanDien:Nguong", "0.5"), ("DieuPhoi:CheDoMock", "true"))));
        Assert.Equal(["BoQuaDangNhap", "NhanDien:SoLuong"],
            DocCauHinh.CanMoLai(cu, Doc(("BoQuaDangNhap", "true"), ("NhanDien:SoLuong", "4"))));
    }

    [Fact]
    public void DoiBroker_ChiKhiDiaChiHoacClientIdDoi()
    {
        Assert.False(DocCauHinh.DoiBroker(new CauHinhMqtt(), new CauHinhMqtt { ChoPhanHoiMs = 5000 }));
        Assert.True(DocCauHinh.DoiBroker(new CauHinhMqtt(), new CauHinhMqtt { Port = 1884 }));
    }
}
