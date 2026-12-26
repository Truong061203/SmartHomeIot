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

    public ObservableCollection<CongCom> CacCong { get; } = [];
    public ObservableCollection<MangWifi> CacMang { get; } = [];

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(QuetCommand), nameof(KetNoiWifiCommand))]
    private CongCom? _congChon;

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
    public bool CoCong => CongChon?.Esp is not null;
    [ObservableProperty] private string _trangThaiMang = "";
    [ObservableProperty] private string _nhacMang = "Cắm ESP32 để tự tìm mạng Wi-Fi.";
    [ObservableProperty] private bool _hienMatKhau;
    private bool _dangNapCong;
    private bool _daDong;
    private bool _canTim;
    private int _thuLai;
    private DateTime _lanThuKe;
    public bool CoThongBaoWifi => !string.IsNullOrEmpty(ThongBaoWifi);
    public bool WifiLoi => CoThongBaoWifi && !WifiThanhCong;

    partial void OnThongBaoWifiChanged(string value) => OnPropertyChanged(nameof(CoThongBaoWifi));
    partial void OnWifiThanhCongChanged(bool value) => OnPropertyChanged(nameof(WifiLoi));
    partial void OnCongChonChanged(CongCom? value)
    {
        OnPropertyChanged(nameof(CoCong));
        if (_dangNapCong) return;
        XoaMang();
        ThongBaoCong = CoCong ? "Đã nhận ESP32" : "Chưa nhận được phản hồi từ ESP32.";
        if (CoCong && !DangBan) _ = QuetAsync();
    }

    partial void OnSsidChanged(string value)
    {
        MatKhauWifi = "";
        HienMatKhau = false;
    }

    private void XoaMang()
    {
        CacMang.Clear();
        MangChon = null;
        Ssid = MatKhauWifi = TrangThaiMang = ThongBaoWifi = "";
        DaQuet = HienMatKhau = WifiThanhCong = false;
        NhacMang = "Cắm ESP32 để tự tìm mạng Wi-Fi.";
    }

    [RelayCommand]
    private void TimIp() => BrokerMoi = DiaChiBrokerGoiY("127.0.0.1");

    internal Task<string[]> DocCongAsync() => Task.Run(_usb.CongHienTai);

    internal async Task KiemTraCongAsync(string[] cong)
    {
        if (_daDong) return;
        bool doi = !cong.Order().SequenceEqual(CacCong.Select(c => c.Cong).Order());
        if (doi && !_dangNapCong)
        {
            if (!_canTim) _thuLai = 0;
            _canTim = true;
            if (CongChon != null && !cong.Contains(CongChon.Cong))
            {
                _huyUsb?.Cancel();
                CongChon = null;
                CacCong.Clear();
                ThongBaoCong = "Đã ngắt USB. Cắm lại ESP32 để tự kết nối.";
            }
        }
        if (DangBan || _dangNapCong) return;
        if (!_canTim && (CoCong || cong.Length == 0 || _thuLai >= 5 || DateTime.UtcNow < _lanThuKe)) return;
        _canTim = false;
        await LamMoiCongAsync();
    }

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
        if (DangBan || _daDong) return;
        var cu = CongChon?.Cong;
        const string dangTim = "Đang tìm ESP32…";
        await ChayUsbAsync(async ct =>
        {
            ThongBaoCong = dangTim;
            var kq = await _usb.TimEspAsync(ct);
            ct.ThrowIfCancellationRequested();
            _dangNapCong = true;
            try
            {
                CacCong.Clear();
                foreach (var c in kq.DanhSach) CacCong.Add(c);
                CongChon = CacCong.FirstOrDefault(c => c.Cong == cu && c.Esp != null)
                    ?? CacCong.FirstOrDefault(c => c.Esp != null) ?? CacCong.FirstOrDefault();
            }
            finally { _dangNapCong = false; }
            if (!CoCong || cu != CongChon?.Cong) XoaMang();
            ThongBaoCong = ThongBaoTimCong(kq, CongChon);
            _canTim = false;
            _thuLai = CoCong ? 0 : _thuLai + 1;
            _lanThuKe = DateTime.UtcNow.AddSeconds(3);
        }, "Không tìm được cổng COM, vui lòng thử lại.");
        if (ThongBaoCong == dangTim) ThongBaoCong = "Tìm ESP32 bị lỗi. Bấm Làm mới để thử lại.";
        if (!_daDong && CoCong && !_canTim && Loi == null && (!DaQuet || cu != CongChon?.Cong))
            await QuetAsync();
    }

    [RelayCommand(CanExecute = nameof(CoCong))]
    private async Task QuetAsync()
    {
        if (!CoCong || DangBan) return;
        await ChayUsbAsync(async ct =>
        {
            ThongBaoWifi = "";
            NhacMang = "Đang quét mạng 2,4 GHz…";
            CacMang.Clear();
            DaQuet = false;
            var kq = await _usb.QuetWifiAsync(CongChon!.Cong, ct);
            ct.ThrowIfCancellationRequested();
            TrangThaiMang = kq.TrangThai;
            if (!kq.Ok) { NhacMang = "Quét chưa thành công. Hãy thử lại."; WifiThatBai(kq.Loi); return; }
            foreach (var m in kq.DanhSachMang) CacMang.Add(m);
            DaQuet = true;
            NhacMang = CacMang.Count == 0 ? "Không tìm thấy mạng 2,4 GHz. Bạn có thể nhập tên mạng bên phải."
                : $"Tìm thấy {CacMang.Count} mạng 2,4 GHz";
        }, "Không quét được Wi-Fi, vui lòng thử lại.");
        if (Loi != null) NhacMang = Loi;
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
            HienMatKhau = false;
            TrangThaiMang = $"Wi-Fi {Ssid.Trim()}   ·   IP {kq.Ip}   ·   MQTT đã kiểm tra";
            ThongBaoWifi = $"Đã lưu trên ESP32. Nó vào mạng {Ssid.Trim()} (IP {kq.Ip}) và tới được broker.";
            MatKhauWifi = "";
        }, "Không gửi được cấu hình cho ESP32, vui lòng thử lại.");
    }

    private static string ThongBaoTimCong(KetQuaTimEsp kq, CongCom? chon)
    {
        if (chon?.Esp != null) return "Đã nhận ESP32";
        if (kq.CongBan.Count > 0)
            return $"Không thấy ESP32. {string.Join(", ", kq.CongBan)} đang bị chương trình khác dùng (đóng Serial Monitor của Arduino IDE rồi bấm Làm mới).";
        if (chon is not null)
            return $"{chon.Cong} ({chon.MoTa}) không trả lời. Kiểm tra đã nạp firmware mới chưa, rồi bấm Làm mới.";
        return kq.DanhSach.Count > 0
            ? "Không thấy ESP32 trên các cổng này. Kiểm tra cáp USB và driver, rồi bấm Làm mới."
            : "Đang chờ ESP32 qua USB";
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
                if (!_canTim) ThongBaoCong = "";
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
