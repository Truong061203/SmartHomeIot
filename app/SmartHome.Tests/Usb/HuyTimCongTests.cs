using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Mqtt;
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

    private sealed class DichVuGia : IUsbEspService, IBlynkService
    {
        public TaskCompletionSource<KetQuaTimEsp> Tim { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public CancellationToken Token { get; private set; }
        public Task<KetQuaTimEsp> TimEspAsync(CancellationToken ct = default)
        {
            Token = ct;
            return Tim.Task;
        }
        public Task<KetQuaUsb> QuetWifiAsync(string cong, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<KetQuaUsb> KetNoiAsync(string cong, string ssid, string matKhau, string broker, CancellationToken ct = default) => throw new NotSupportedException();
        public bool CoToken => false;
        public bool DaKetNoi => false;
        public string? Loi => null;
        public event EventHandler? TrangThaiDoi { add { } remove { } }
        public Task<KetQuaBlynk> KiemTraAsync(string token, CancellationToken ct = default) => throw new NotSupportedException();
        public void LuuToken(string? token) => throw new NotSupportedException();
    }
}