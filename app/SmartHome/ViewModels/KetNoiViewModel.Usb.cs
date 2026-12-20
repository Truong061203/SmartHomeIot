using System.Collections.ObjectModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.ViewModels;

// Phan "Wi-Fi ESP32 qua USB" cua man Ket noi: chon cong COM, quet mang, gui Wi-Fi + IP broker
public sealed partial class KetNoiViewModel
{
    private readonly IUsbEspService _usb;
    private CancellationTokenSource? _huyUsb;

    public ObservableCollection<EspUsb> CacCong { get; } = [];
    public ObservableCollection<MangWifi> CacMang { get; } = [];

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(QuetCommand), nameof(KetNoiWifiCommand))]
    private EspUsb? _congChon;

    [ObservableProperty] private MangWifi? _mangChon;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(KetNoiWifiCommand))] private string _ssid = "";
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(KetNoiWifiCommand))] private string _matKhauWifi = "";
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(KetNoiWifiCommand))] private string _brokerMoi = "";
    [ObservableProperty] private string _thongBaoCong = "";
    [ObservableProperty] private string _thongBaoWifi = "";
    [ObservableProperty] private bool _wifiThanhCong;
    [ObservableProperty] private bool _wifiSaiMatKhau;
    [ObservableProperty] private bool _daQuet;

    public string NhanQuet => DaQuet ? "Quét lại" : "Quét Wi-Fi";
    partial void OnDaQuetChanged(bool value) => OnPropertyChanged(nameof(NhanQuet));
    public bool CoCong => CongChon is not null;
    public bool CoThongBaoWifi => !string.IsNullOrEmpty(ThongBaoWifi);
    public bool WifiLoi => CoThongBaoWifi && !WifiThanhCong;

    partial void OnThongBaoWifiChanged(string value) => OnPropertyChanged(nameof(CoThongBaoWifi));
    partial void OnWifiThanhCongChanged(bool value) => OnPropertyChanged(nameof(WifiLoi));
    partial void OnCongChonChanged(EspUsb? value) => OnPropertyChanged(nameof(CoCong));

    partial void OnMangChonChanged(MangWifi? value)
    {
        if (value is null) return;
        Ssid = value.Ssid;
        WifiSaiMatKhau = false;
    }

    partial void OnMatKhauWifiChanged(string value) => WifiSaiMatKhau = false;

    private bool DuDieuKien => CoCong && Ssid.Trim().Length > 0 && BrokerMoi.Trim().Length > 0;

    [RelayCommand]
    private async Task LamMoiCongAsync()
    {
        const string dangTim = "Đang tìm ESP32 trên các cổng COM...";
        await ChayUsbAsync(async ct =>
        {
            ThongBaoCong = dangTim;
            var kq = await _usb.TimEspAsync(ct);
            ct.ThrowIfCancellationRequested();
            CacCong.Clear();
            foreach (var e in kq.Esp) CacCong.Add(e);
            CongChon = CacCong.FirstOrDefault();
            ThongBaoCong = CongChon is not null
                ? $"Đã nhận ESP32 · {CongChon.Cong} · {CongChon.Ten} · fw {CongChon.PhienBan}"
                : kq.CongBan.Count > 0
                    ? $"Không thấy ESP32. {string.Join(", ", kq.CongBan)} đang bị chương trình khác dùng (đóng Serial Monitor của Arduino IDE rồi bấm Làm mới)."
                    : "Không thấy ESP32. Kiểm tra cáp USB và driver, rồi bấm Làm mới.";
        }, "Không tìm được cổng COM, vui lòng thử lại.");
        // Loi lot ra thi ChayAsync da bao; khong de dong chu ket o "Dang tim"
        if (ThongBaoCong == dangTim) ThongBaoCong = "Tìm ESP32 bị lỗi. Bấm Làm mới để thử lại.";
    }

    [RelayCommand(CanExecute = nameof(CoCong))]
    private async Task QuetAsync()
    {
        await ChayUsbAsync(async ct =>
        {
            ThongBaoWifi = "";
            var kq = await _usb.QuetWifiAsync(CongChon!.Cong, ct);
            ct.ThrowIfCancellationRequested();
            if (!kq.Ok) { WifiThatBai(kq.Loi); return; }
            CacMang.Clear();
            foreach (var m in kq.DanhSachMang) CacMang.Add(m);
            DaQuet = true;
        }, "Không quét được Wi-Fi, vui lòng thử lại.");
    }

    [RelayCommand(CanExecute = nameof(DuDieuKien))]
    private async Task KetNoiWifiAsync()
    {
        await ChayUsbAsync(async ct =>
        {
            WifiThanhCong = false;
            WifiSaiMatKhau = false;
            ThongBaoWifi = "";
            var kq = await _usb.KetNoiAsync(CongChon!.Cong, Ssid.Trim(), MatKhauWifi, BrokerMoi.Trim(), ct);
            ct.ThrowIfCancellationRequested();
            if (!kq.Ok) { WifiThatBai(kq.Loi); return; }
            WifiThanhCong = true;
            ThongBaoWifi = $"Đã lưu trên ESP32. Nó vào mạng {Ssid.Trim()} (IP {kq.Ip}) và tới được broker.";
            MatKhauWifi = "";
        }, "Không gửi được cấu hình cho ESP32, vui lòng thử lại.");
    }

    private void WifiThatBai(LoiUsb loi)
    {
        WifiThanhCong = false;
        WifiSaiMatKhau = loi == LoiUsb.SaiMatKhau;
        ThongBaoWifi = loi switch
        {
            LoiUsb.SaiMatKhau => "Sai mật khẩu, nhập lại. ESP32 giữ cấu hình cũ.",
            LoiUsb.KhongThayMang => "ESP32 không thấy mạng này (có thể là mạng 5 GHz). Giữ cấu hình cũ.",
            LoiUsb.HetGio => "Hết giờ chờ vào mạng. ESP32 giữ cấu hình cũ.",
            LoiUsb.KhongToiBroker => "Vào được Wi-Fi nhưng không tới broker. Kiểm tra IP laptop, tường lửa và cổng 1883. ESP32 giữ cấu hình cũ.",
            LoiUsb.CongBan => "Cổng đang bị chương trình khác dùng (Serial Monitor?). Đóng nó rồi thử lại.",
            LoiUsb.KhongTraLoi or LoiUsb.KhongGhiDuoc => "ESP32 không trả lời. Kiểm tra cáp USB, driver và cổng COM.",
            _ => "ESP32 không hiểu lệnh. Nạp lại firmware bản mới rồi thử lại.",
        };
    }

    private Task ChayUsbAsync(Func<CancellationToken, Task> tacVu, string loi) =>
        ChayAsync(async () =>
        {
            var ct = HuyMoi();
            try { await tacVu(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Rời trang trong lúc tìm COM, quét hoặc kết nối Wi-Fi.
                ThongBaoCong = "";
            }
        }, loi);

    private CancellationToken HuyMoi()
    {
        _huyUsb?.Cancel();
        _huyUsb?.Dispose();
        _huyUsb = new CancellationTokenSource();
        return _huyUsb.Token;
    }

    // Broker dat 127.0.0.1 thi ESP32 khong toi duoc: goi y IP mang LAN cua laptop
    private static string DiaChiBrokerGoiY(string cauHinh)
    {
        if (IPAddress.TryParse(cauHinh, out var ip) && !IPAddress.IsLoopback(ip)) return cauHinh;
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            var props = nic.GetIPProperties();
            if (props.GatewayAddresses.All(g => g.Address.AddressFamily != AddressFamily.InterNetwork)) continue;
            var v4 = props.UnicastAddresses.FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork);
            if (v4 is not null) return v4.Address.ToString();
        }
        return cauHinh;
    }
}
