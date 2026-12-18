using SmartHome.Models;
using SmartHome.Services.Mqtt;
using SmartHome.Services.Security;

namespace SmartHome.Tests.AnNinh;

public class QuyenVaPayloadCanhBaoTests
{
    [Theory]
    [InlineData("""{"type":"DOT_NHAP","ts":1797480000}""", "DOT_NHAP")]
    [InlineData("""{"type":"GAS","ts":0}""", "GAS")]
    [InlineData("""{"ts":0}""", null)]
    [InlineData("""{"type":5}""", null)]
    [InlineData("[]", null)]
    [InlineData("hong", null)]
    [InlineData("", null)]
    public void DocLoaiCanhBao(string payload, string? mongDoi) =>
        Assert.Equal(mongDoi, MqttPayload.DocLoaiCanhBao(payload));

    [Theory]
    [InlineData(VaiTro.Admin, LoaiCanhBao.Gas, true)]
    [InlineData(VaiTro.Admin, LoaiCanhBao.Offline, true)]
    [InlineData(VaiTro.Admin, LoaiCanhBao.NguoiLa, true)]
    [InlineData(VaiTro.Admin, LoaiCanhBao.DotNhap, true)]
    [InlineData(VaiTro.ThanhVien, LoaiCanhBao.Gas, true)]
    [InlineData(VaiTro.ThanhVien, LoaiCanhBao.Offline, true)]
    [InlineData(VaiTro.ThanhVien, LoaiCanhBao.NguoiLa, false)]
    [InlineData(VaiTro.ThanhVien, LoaiCanhBao.DotNhap, false)]
    [InlineData(VaiTro.Khach, LoaiCanhBao.Gas, false)]
    [InlineData(VaiTro.Khach, LoaiCanhBao.Offline, false)]
    public void ThayCanhBao_TheoVaiTro(VaiTro vaiTro, LoaiCanhBao loai, bool thay) =>
        Assert.Equal(thay, PhanQuyen.ThayCanhBao(vaiTro, loai));
}
