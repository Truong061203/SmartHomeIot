using SmartHome.Models;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Mqtt;

namespace SmartHome.Tests.DieuPhoi;

public class QuyTacDieuKhienTests
{
    private static YeuCauDieuKhien Yc(VaiTro vt, ThietBi tb) => new(1, "lan", vt, tb, true, NguonLenh.Button);

    [Theory]
    [InlineData(VaiTro.Admin, ThietBi.Quat)]
    [InlineData(VaiTro.ThanhVien, ThietBi.DenPhongNgu)]
    [InlineData(VaiTro.Khach, ThietBi.DenHanhLang)]
    public void DuocGui_KhiCoQuyenVaOnline(VaiTro vt, ThietBi tb) =>
        Assert.Null(QuyTacDieuKhien.KiemTra(Yc(vt, tb), true));

    [Theory]
    [InlineData(VaiTro.Admin)]
    [InlineData(VaiTro.Khach)]
    public void MatKetNoi_Chan(VaiTro vt) =>
        Assert.Equal(KetQuaDieuKhien.MatKetNoi, QuyTacDieuKhien.KiemTra(Yc(vt, ThietBi.DenPhongKhach), false));

    [Theory]
    [InlineData(VaiTro.Admin)]
    [InlineData(VaiTro.Khach)]
    public void Cua_KhongDiQuaDay(VaiTro vt) =>
        Assert.Equal(KetQuaDieuKhien.KhongHopLe, QuyTacDieuKhien.KiemTra(Yc(vt, ThietBi.Cua), true));

    [Fact]
    public void VaoNhatKy_DungMa()
    {
        Assert.Equal((KetQuaLenh.Ok, null), QuyTacDieuKhien.VaoNhatKy(KetQuaDieuKhien.DaGui));
        Assert.Equal((KetQuaLenh.Ok, null), QuyTacDieuKhien.VaoNhatKy(KetQuaDieuKhien.DaXacNhan));
        Assert.Equal(KetQuaLenh.Ok, QuyTacDieuKhien.VaoNhatKy(KetQuaDieuKhien.DaSan).Item1);
        Assert.Equal(KetQuaLenh.KhongPhanHoi, QuyTacDieuKhien.VaoNhatKy(KetQuaDieuKhien.KhongPhanHoi).Item1);
        Assert.Equal(KetQuaLenh.Chan, QuyTacDieuKhien.VaoNhatKy(KetQuaDieuKhien.KhongCoQuyen).Item1);
        Assert.Equal(KetQuaLenh.Loi, QuyTacDieuKhien.VaoNhatKy(KetQuaDieuKhien.MatKetNoi).Item1);
        Assert.Equal("ON", QuyTacDieuKhien.Lenh(true));
        Assert.Equal("OFF", QuyTacDieuKhien.Lenh(false));
    }

    [Theory]
    [InlineData(ThietBi.DenPhongKhach, "home/den/phongkhach/set", "home/den/phongkhach/state")]
    [InlineData(ThietBi.DenPhongNgu, "home/den/phongngu/set", "home/den/phongngu/state")]
    [InlineData(ThietBi.DenHanhLang, "home/den/hanhlang/set", "home/den/hanhlang/state")]
    [InlineData(ThietBi.Quat, "home/quat/set", "home/quat/state")]
    public void Topic_KhopFirmware(ThietBi tb, string set, string state)
    {
        Assert.Equal(set, MqttPayload.TopicSetThietBi(tb));
        Assert.Equal(state, MqttPayload.TopicStateThietBi(tb));
        Assert.Equal(tb, MqttPayload.ThietBiTheoTopicState(state));
        Assert.Contains(state, MqttPayload.TopicNghe);
    }

    [Fact]
    public void Payload_DocBatTat()
    {
        Assert.True(MqttPayload.DocBatTat("ON"));
        Assert.False(MqttPayload.DocBatTat(" OFF\n"));
        Assert.Null(MqttPayload.DocBatTat("xyz"));
        Assert.Null(MqttPayload.TopicSetThietBi(ThietBi.Cua));
        Assert.Null(MqttPayload.ThietBiTheoTopicState("home/cua/state"));
    }

    [Fact]
    public void Quat_TatKhiGasKhoa_Chan() =>
        Assert.Equal(KetQuaDieuKhien.QuatBiKhoa,
            QuyTacDieuKhien.KiemTra(new(1, "lan", VaiTro.Admin, ThietBi.Quat, false, NguonLenh.Button), true, true));

    [Fact]
    public void Quat_BatKhiGasKhoa_VanGui() =>
        Assert.Null(QuyTacDieuKhien.KiemTra(new(1, "lan", VaiTro.Admin, ThietBi.Quat, true, NguonLenh.Button), true, true));

    [Fact]
    public void Den_TatKhiGasKhoa_VanGui() =>
        Assert.Null(QuyTacDieuKhien.KiemTra(new(1, "lan", VaiTro.Admin, ThietBi.DenPhongKhach, false, NguonLenh.Button), true, true));
}
