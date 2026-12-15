using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Mqtt;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Hop Doi PIN mo cua chung (ST22): gui home/cua/pin/set qua MQTT, doi ESP32 tra home/cua/pin/ketqua.
// Khong ghi PIN ra log, khong luu o dau.
public sealed partial class DoiPinViewModel : ViewModelBase, IDisposable
{
    private static readonly TimeSpan ChoKetQua = TimeSpan.FromSeconds(10);

    private readonly IMqttService _mqtt;
    private readonly string _nguoi;

    public DoiPinViewModel(IMqttService mqtt, IPhienDangNhap phien, ILogger<DoiPinViewModel> logger) : base(logger)
    {
        _mqtt = mqtt;
        _nguoi = phien.HienTai?.TenDangNhap ?? throw new InvalidOperationException("Đổi PIN khi chưa đăng nhập");
        _mqtt.TrangThaiDoi += KhiEspDoi;
    }

    public void Dispose() => _mqtt.TrangThaiDoi -= KhiEspDoi;

    private void KhiEspDoi(object? sender, EventArgs e) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
    {
        OnPropertyChanged(nameof(TrangThaiEsp32));
        OnPropertyChanged(nameof(EspSan));
        DoiCommand.NotifyCanExecuteChanged();
    });

    // Chua co ESP32 thi khoa nut Doi PIN, tu mo lai khi ESP32 ket noi
    public bool EspSan => _mqtt.Esp32Online;

    public event EventHandler? Dong;

    [ObservableProperty] private string _matKhauCu = "";
    [ObservableProperty] private string _pinMoi = "";
    [ObservableProperty] private string _nhapLai = "";

    public string TrangThaiEsp32 => _mqtt.Esp32Online ? "ESP32 đang kết nối." : "ESP32 chưa kết nối, chưa đổi PIN được. Nút sẽ mở khi ESP32 kết nối lại.";

    [RelayCommand]
    private void Huy() => Dong?.Invoke(this, EventArgs.Empty);

    [RelayCommand(CanExecute = nameof(EspSan))]
    private async Task DoiAsync()
    {
        Loi = KiemTraPin.Kiem(MatKhauCu, PinMoi, NhapLai);
        if (Loi != null) return;
        if (!_mqtt.Esp32Online) { Loi = "ESP32 chưa kết nối nên chưa đổi PIN được."; return; }

        await ChayAsync(async () =>
        {
            var cho = new TaskCompletionSource<KetQuaCuaEsp32>(TaskCreationOptions.RunContinuationsAsynchronously);
            void KhiCoKq(object? s, KetQuaCuaEsp32 kq) { if (kq.By == _nguoi) cho.TrySetResult(kq); }
            _mqtt.CoKetQuaPin += KhiCoKq;
            try
            {
                long ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string tin = MqttPayload.TaoLenhDoiPin(MatKhauCu, PinMoi, _nguoi, ts);
                if (!await _mqtt.GuiAsync(MqttPayload.TopicPinSet, tin)) { Loi = "Chưa gửi được lệnh tới broker."; return; }
                if (await Task.WhenAny(cho.Task, Task.Delay(ChoKetQua)) != cho.Task) { Loi = "ESP32 không trả lời, thử lại sau."; return; }
                string kq = cho.Task.Result.Kq;
                Logger.LogInformation("Đổi PIN cửa chung bởi {Nguoi}: kết quả {KetQua}", _nguoi, kq);
                if (kq == "OK") Dong?.Invoke(this, EventArgs.Empty);
                else Loi = KiemTraPin.DichKetQua(kq);
            }
            finally
            {
                _mqtt.CoKetQuaPin -= KhiCoKq;
                MatKhauCu = PinMoi = NhapLai = "";
            }
        });
    }
}
