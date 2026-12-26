using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Man Ket noi (chi Admin): trang thai MQTT, ESP32, Blynk va o nhap token Blynk (luu ma hoa DPAPI)
public sealed partial class KetNoiViewModel : ViewModelBase, IDisposable
{
    private readonly IMqttService _mqtt;
    private readonly IBlynkService _blynk;
    private readonly CauHinhMqtt _cauHinh;

    public KetNoiViewModel(IMqttService mqtt, IBlynkService blynk, IOptions<CauHinhMqtt> cauHinh,
        IUsbEspService usb, ILogger<KetNoiViewModel> logger) : base(logger)
    {
        _mqtt = mqtt;
        _blynk = blynk;
        _cauHinh = cauHinh.Value;
        _usb = usb;
        BrokerMoi = DiaChiBrokerGoiY(_cauHinh.BrokerIp);
        _ = LamMoiCongAsync();
        _mqtt.TrangThaiDoi += KhiDoi;
        _blynk.TrangThaiDoi += KhiDoi;
        BatDauDoCong();
    }

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(KiemTraCommand), nameof(LuuCommand))]
    private string _token = "";

    [ObservableProperty] private string _ketQuaKiemTra = "";
    [ObservableProperty] private bool _kiemTraTot;

    public string Broker => $"{_cauHinh.BrokerIp}:{_cauHinh.Port}";
    public bool MqttOk => _mqtt.DaKetNoi;
    public string MqttChu => MqttOk ? "Đang chạy" : "Mất kết nối";
    public bool EspOk => _mqtt.CoThietBi;
    public string EspChu => _mqtt.QuaUsb ? "Đã kết nối qua USB" : EspOk ? "Đã kết nối" : "Mất kết nối";
    public bool BlynkOk => _blynk.DaKetNoi;
    public string BlynkChu => !_blynk.CoToken ? "Chưa có token" : BlynkOk ? "Đã kết nối" : "Mất kết nối";
    public string BlynkMoTa => _blynk.Loi ?? (_blynk.CoToken
        ? "Token đã lưu (mã hóa theo tài khoản Windows). Điện thoại bấm V4–V7 để bật đèn, quạt; V0 để mở cửa."
        : "Chưa nhập token. Lấy token ở Blynk Console, mục Device, rồi dán vào ô bên dưới.");
    public bool CoToken => _blynk.CoToken;

    private bool CoNhap => !string.IsNullOrWhiteSpace(Token);

    [RelayCommand(CanExecute = nameof(CoNhap))]
    private async Task KiemTraAsync()
    {
        await ChayAsync(async () =>
        {
            var kq = await _blynk.KiemTraAsync(Token);
            KiemTraTot = kq == KetQuaBlynk.Ok;
            KetQuaKiemTra = kq switch
            {
                KetQuaBlynk.Ok => "Token đúng.",
                KetQuaBlynk.TokenSai => "Token không đúng.",
                _ => "Không tới được blynk.cloud, kiểm tra Internet.",
            };
        });
    }

    [RelayCommand(CanExecute = nameof(CoNhap))]
    private void Luu()
    {
        _blynk.LuuToken(Token);
        Token = "";
        KiemTraTot = true;
        KetQuaKiemTra = "Đã lưu token.";
        LamMoi();
    }

    [RelayCommand]
    private void Xoa()
    {
        _blynk.LuuToken(null);
        Token = "";
        KiemTraTot = false;
        KetQuaKiemTra = "Đã xóa token.";
        LamMoi();
    }

    private void KhiDoi(object? sender, EventArgs e) => Application.Current?.Dispatcher.InvokeAsync(LamMoi);

    private void LamMoi()
    {
        foreach (string ten in new[] { nameof(MqttOk), nameof(MqttChu), nameof(EspOk), nameof(EspChu), nameof(BlynkOk),
                     nameof(BlynkChu), nameof(BlynkMoTa), nameof(CoToken) })
            OnPropertyChanged(ten);
    }

    public void Dispose()
    {
        _daDong = true;
        DungDoCong();
        _mqtt.TrangThaiDoi -= KhiDoi;
        _blynk.TrangThaiDoi -= KhiDoi;
        _huyUsb?.Cancel();
        _huyUsb?.Dispose();
        _huyUsb = null;
    }
}
