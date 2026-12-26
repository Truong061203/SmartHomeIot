using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Mqtt;
using SmartHome.Services.Usb;
using SmartHome.ViewModels;

namespace SmartHome.Tests.Usb;

public class HuyTimCongTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChiBoQuaKhiRoiTrang(bool roiTrang)
    {
        var opts = Options.Create(new CauHinhMqtt { BrokerIp = "192.168.1.2" });
        await using var mqtt = new MqttService(opts, NullLogger<MqttService>.Instance);
        var gia = new DichVuGia();
        using var vm = new KetNoiViewModel(mqtt, gia, opts, gia, NullLogger<KetNoiViewModel>.Instance);
        var xong = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.DangBan) && !vm.DangBan) xong.TrySetResult();
        };
        Assert.True(vm.DangBan);
        if (roiTrang) vm.Dispose();
        Assert.Equal(roiTrang, gia.Token.IsCancellationRequested);
        gia.Tim.SetCanceled(gia.Token);
        await xong.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(!roiTrang, !string.IsNullOrEmpty(vm.Loi));
        Assert.Equal(roiTrang, string.IsNullOrEmpty(vm.ThongBaoCong));
    }

    [Fact]
    public void ChiDoUsbDangCam()
    {
        var ports = UsbEspService.LocUsb(["COM5", "COM6", "COM4", "COM1"], new()
        {
            ["COM4"] = ("CP210x", true), ["COM5"] = ("Bluetooth", false),
            ["COM6"] = ("Bluetooth", false), ["COM8"] = ("CH340", true)
        });
        Assert.Equal("COM4", Assert.Single(ports));
    }

    [Fact]
    public void TrangThaiMangCuaBo()
    {
        var tt = UsbPhanHoi.DocTrangThai("""{"ok":true,"wifi":true,"ssid":"Nha","broker":false,"ip":"192.168.0.13"}""");
        Assert.Contains("Nha", tt);
        Assert.Contains("192.168.0.13", tt);
        Assert.Contains("chưa kết nối", tt);
        Assert.Empty(UsbPhanHoi.DocTrangThai(null));
    }

    private static readonly CongCom Bo = new("COM4", "CP210x", true, new("COM4", "SmartHome", "3", true));

    [Fact]
    public async Task CamRut_TuQuetMotLanVaXoaMangCu()
    {
        var opts = Options.Create(new CauHinhMqtt { BrokerIp = "192.168.1.2" });
        await using var mqtt = new MqttService(opts, NullLogger<MqttService>.Instance);
        var gia = new DichVuGia { DanhSach = [] };
        using var vm = new KetNoiViewModel(mqtt, gia, opts, gia, NullLogger<KetNoiViewModel>.Instance);
        Assert.False(vm.CoCong);
        gia.DanhSach = [Bo];
        await vm.KiemTraCongAsync(["COM4"]);
        await vm.KiemTraCongAsync(["COM4"]);
        Assert.True(vm.CoCong);
        Assert.Equal(1, gia.SoLan);
        vm.MangChon = Assert.Single(vm.CacMang);
        vm.MatKhauWifi = "test";
        gia.DanhSach = [];
        await vm.KiemTraCongAsync([]);
        Assert.False(vm.CoCong);
        Assert.Empty(vm.CacMang);
        Assert.Empty(vm.MatKhauWifi);
        Assert.Empty(vm.Ssid);
        gia.DanhSach = [Bo];
        await vm.KiemTraCongAsync(["COM4"]);
        Assert.Equal(2, gia.SoLan);
    }

    [Fact]
    public async Task RutGiuaLucQuet_BoQuaKetQuaTraMuon()
    {
        var opts = Options.Create(new CauHinhMqtt { BrokerIp = "192.168.1.2" });
        await using var mqtt = new MqttService(opts, NullLogger<MqttService>.Instance);
        var gia = new DichVuGia { DanhSach = [], ChoQuet = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        using var vm = new KetNoiViewModel(mqtt, gia, opts, gia, NullLogger<KetNoiViewModel>.Instance);
        gia.DanhSach = [Bo];
        var dangQuet = vm.KiemTraCongAsync(["COM4"]);
        Assert.True(vm.DangBan);
        await vm.KiemTraCongAsync([]);
        gia.ChoQuet.SetResult(new(LoiUsb.KhongCo, Mang: [new("Cu", -50, true)]));
        await dangQuet;
        Assert.False(vm.CoCong);
        Assert.Empty(vm.CacMang);
        Assert.False(vm.DaQuet);
        Assert.Null(vm.Loi);
    }

    [Fact]
    public async Task ChuaHandshake_KhongQuetVaKhongGuiMatKhau()
    {
        var opts = Options.Create(new CauHinhMqtt { BrokerIp = "192.168.1.2" });
        await using var mqtt = new MqttService(opts, NullLogger<MqttService>.Instance);
        var gia = new DichVuGia { DanhSach = [Bo with { Esp = null }] };
        using var vm = new KetNoiViewModel(mqtt, gia, opts, gia, NullLogger<KetNoiViewModel>.Instance);
        vm.Ssid = "Nha";
        Assert.False(vm.KetNoiWifiCommand.CanExecute(null));
        Assert.False(vm.QuetCommand.CanExecute(null));
        Assert.Equal(0, gia.SoLan);
    }
    private sealed class DichVuGia : IUsbEspService, IBlynkService
    {
        public TaskCompletionSource<KetQuaTimEsp> Tim { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CongCom[]? DanhSach { get; set; }
        public TaskCompletionSource<KetQuaUsb>? ChoQuet { get; init; }
        public int SoLan { get; private set; }
        public string[] CongHienTai() => DanhSach?.Select(x => x.Cong).ToArray() ?? [];
        public CancellationToken Token { get; private set; }
        public Task<KetQuaTimEsp> TimEspAsync(CancellationToken ct = default)
        {
            Token = ct;
            return DanhSach == null ? Tim.Task : Task.FromResult(new KetQuaTimEsp(DanhSach, []));
        }
        public Task<KetQuaUsb> QuetWifiAsync(string cong, CancellationToken ct = default)
        {
            SoLan++;
            return ChoQuet?.Task ?? Task.FromResult(new KetQuaUsb(LoiUsb.KhongCo, Mang: [new("Nha", -50, true)]));
        }
        public Task<KetQuaUsb> KetNoiAsync(string cong, string ssid, string matKhau, string broker, CancellationToken ct = default) => throw new NotSupportedException();
        public bool CoToken => false;
        public bool DaKetNoi => false;
        public string? Loi => null;
        public event EventHandler? TrangThaiDoi { add { } remove { } }
        public Task<KetQuaBlynk> KiemTraAsync(string token, CancellationToken ct = default) => throw new NotSupportedException();
        public void LuuToken(string? token) => throw new NotSupportedException();
    }
}