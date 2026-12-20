using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Man Tong quan (TQ11-TQ13, hop TQ21). Admin thay du: dai trang thai, moi truong, thiet bi, canh bao.
// Thanh vien khong co dai va khong thay canh bao nguoi la. Khach chi thay moi truong, den va quat.
public sealed partial class TongQuanViewModel : ViewModelBase, IDisposable
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private readonly IMqttService _mqtt;
    private readonly IBlynkService _blynk;
    private readonly ILichSuService _lichSu;
    private readonly INhatKyLenhService _nhatKy;
    private readonly NguoiDungPhien _nguoi;
    private readonly ILogger<TongQuanViewModel> _logger;
    private readonly DispatcherTimer _dongHo = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _nhip;
    private string _cuaGanNhat = "";

    public TongQuanViewModel(
        IMqttService mqtt, IBlynkService blynk, ILichSuService lichSu, INhatKyLenhService nhatKy, IPhienDangNhap phien,
        ILogger<TongQuanViewModel> logger) : base(logger)
    {
        _mqtt = mqtt;
        _blynk = blynk;
        _lichSu = lichSu;
        _nhatKy = nhatKy;
        _logger = logger;
        _nguoi = phien.HienTai ?? throw new InvalidOperationException("Mở màn Tổng quan khi chưa đăng nhập");
        LaAdmin = _nguoi.VaiTro == VaiTro.Admin;
        LaKhach = _nguoi.VaiTro == VaiTro.Khach;
        _mqtt.TrangThaiDoi += KhiTrangThaiDoi;
        _blynk.TrangThaiDoi += KhiTrangThaiDoi;
        _dongHo.Tick += (_, _) => MoiGiay();
        _dongHo.Start();
        CapNhatThietBi();
        MoiGiay();
        _ = TaiAsync();
    }

    // Shell gan vao: "Thiết bị & Cửa" hoac "Lịch sử"
    public Action<string>? DiDen { get; set; }

    public bool LaAdmin { get; }
    public bool LaKhach { get; }
    public bool KhongPhaiKhach => !LaKhach;

    public ObservableCollection<ThietBiDong> ThietBiDong { get; } =
    [
        new(ThietBi.DenPhongKhach, "Đèn phòng khách", ""),
        new(ThietBi.DenHanhLang, "Đèn hành lang", "Tự bật 10 giây khi PIR thấy người"),
        new(ThietBi.DenPhongNgu, "Đèn phòng ngủ", ""),
        new(ThietBi.Quat, "Quạt hút", "Tự bật khi gas Cảnh báo"),
    ];

    public ObservableCollection<CanhBaoTongQuan> CanhBao { get; } = [];
    public ObservableCollection<DongChiTiet> DongChiTietCanhBao { get; } = [];

    [ObservableProperty] private string _phuDe = "";
    [ObservableProperty] private bool _esp32Online;
    [ObservableProperty] private bool _mqttKetNoi;
    public string Esp32Chu => _mqtt.QuaUsb ? "Dự phòng USB" : Esp32Online ? "Đã kết nối" : "Mất kết nối";
    public string MqttChu => MqttKetNoi ? "Đang chạy" : "Mất kết nối";
    [ObservableProperty] private bool _blynkKetNoi;
    public string BlynkChu => !_blynk.CoToken ? "Chưa có token" : BlynkKetNoi ? "Đã kết nối" : "Mất kết nối";

    [ObservableProperty] private string _nhietDo = "—";
    [ObservableProperty] private string _doAm = "—";
    [ObservableProperty] private string _gas = "—";
    [ObservableProperty] private string _gasNhan = "";
    [ObservableProperty] private string _gasMau = "xam";
    public bool HienNhanGas => GasNhan.Length > 0;
    partial void OnGasNhanChanged(string value) => OnPropertyChanged(nameof(HienNhanGas));
    [ObservableProperty] private string _capNhat = "chưa có dữ liệu";

    [ObservableProperty] private string _cuaChu = "Chưa rõ";
    [ObservableProperty] private string _cuaPhu = "Chưa có lần mở nào";

    [ObservableProperty] private string _moiChu = "Không có cảnh báo mới";
    [ObservableProperty] private string _moiMau = "xam";

    [ObservableProperty] private CanhBaoTongQuan? _dangXem;
    public bool CoHop => DangXem is not null;
    partial void OnDangXemChanged(CanhBaoTongQuan? value) => OnPropertyChanged(nameof(CoHop));

    [RelayCommand]
    private void MoHop(CanhBaoTongQuan? c)
    {
        if (c is null) return;
        DongChiTietCanhBao.Clear();
        DongChiTietCanhBao.Add(new("Thời điểm", c.ThoiDiem));
        DongChiTietCanhBao.Add(new("Nội dung", c.ChiTiet));
        if (c.NguoiLa)
        {
            DongChiTietCanhBao.Add(new("Mỗi lần", "Unknown 3 khung liên tiếp"));
            DongChiTietCanhBao.Add(new("Xử lý", "Từ chối, không mở cửa"));
        }
        DangXem = c;
    }

    [RelayCommand]
    private void DongHop() => DangXem = null;

    [RelayCommand]
    private Task DaXemAsync() => ChayAsync(async () =>
    {
        if (DangXem is { } c) await _lichSu.DanhDauDaXemAsync(c.Id);
        DangXem = null;
        await NapCanhBaoAsync();
    }, "Không đánh dấu được cảnh báo, vui lòng thử lại.");

    [RelayCommand]
    private void XemLichSu()
    {
        DangXem = null;
        DiDen?.Invoke("Lịch sử");
    }

    [RelayCommand]
    private void DenThietBi() => DiDen?.Invoke("Thiết bị & Cửa");

    private async Task TaiAsync()
    {
        try
        {
            await NapCanhBaoAsync();
            await NapCuaAsync();
            await NapLenhCuoiAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không nạp được dữ liệu màn Tổng quan");
        }
    }

    private async Task NapCanhBaoAsync()
    {
        if (LaKhach) return;
        var bayGio = DateTime.Now;
        var hien = await _lichSu.CanhBaoAsync(
            new BoLocLichSu(bayGio.AddDays(-30), bayGio.AddMinutes(1), null), PhanQuyen.LoaiCanhBaoThay(_nguoi.VaiTro));
        CanhBao.Clear();
        foreach (var c in hien.Take(3)) CanhBao.Add(new CanhBaoTongQuan(c));
        int moi = hien.Count(c => !c.DaXem);
        MoiChu = moi > 0 ? $"{moi} mới" : "Không có cảnh báo mới";
        MoiMau = moi > 0 ? "do" : "xam";
    }

    private async Task NapCuaAsync()
    {
        if (LaKhach) return;
        var ds = await _nhatKy.MoCuaGanDayAsync(1);
        _cuaGanNhat = ds.Count > 0 ? "Lần mở gần nhất: " + new LanMoCuaDong(ds[0]).Chu + " · " + new LanMoCuaDong(ds[0]).Gio : "";
        CapNhatCua();
    }

    private async Task NapLenhCuoiAsync()
    {
        var ds = await _nhatKy.LenhCuoiThietBiAsync();
        foreach (var d in ThietBiDong)
            d.LenhGanNhat = ds.FirstOrDefault(l => l.ThietBi == d.ThietBi) is { } l ? NhanLichSu.DongPhuLenh(l) : "";
    }

    private void KhiTrangThaiDoi(object? sender, EventArgs e) =>
        Application.Current?.Dispatcher.InvokeAsync(CapNhatThietBi);

    private void CapNhatThietBi()
    {
        MqttKetNoi = _mqtt.DaKetNoi;
        Esp32Online = _mqtt.CoThietBi;
        BlynkKetNoi = _blynk.DaKetNoi;
        OnPropertyChanged(nameof(BlynkChu));
        OnPropertyChanged(nameof(Esp32Chu));
        OnPropertyChanged(nameof(MqttChu));
        bool doi = false;
        foreach (var d in ThietBiDong)
        {
            var bat = _mqtt.TrangThaiThietBi(d.ThietBi);
            doi |= bat != d.Bat;
            d.Bat = bat;
            d.BiKhoa = d.ThietBi == ThietBi.Quat && _mqtt.QuatBiKhoaGas;
        }
        CapNhatCua();
        if (doi) _ = NapLenhCuoiAsync();
    }

    private void CapNhatCua()
    {
        CuaChu = !_mqtt.Esp32Online ? "Chưa rõ" : _mqtt.Cua switch
        {
            TrangThaiCua.Dong => "Đang đóng",
            TrangThaiCua.Mo => "Đang mở",
            _ => "Chưa rõ",
        };
        CuaPhu = _cuaGanNhat.Length > 0 ? _cuaGanNhat : "Chưa có lần mở nào";
    }

    // Moi giay: dong ho, "cap nhat N giay truoc"; moi 15 giay nap lai canh bao
    private void MoiGiay()
    {
        var bayGio = DateTime.Now;
        string ngay = Vi.DateTimeFormat.GetDayName(bayGio.DayOfWeek).ToLower(Vi);
        ngay = char.ToUpper(ngay[0], Vi) + ngay[1..];
        PhuDe = $"Chào {_nguoi.TenDangNhap} · {ngay} {bayGio:dd/MM/yyyy}, {bayGio:HH:mm}"
            + (LaKhach ? " · tài khoản khách chỉ xem môi trường, đèn và quạt" : "");
        CapNhatMoiTruong(bayGio);
        if (++_nhip % 15 == 0 && !LaKhach) _ = NapCanhBaoAsync();
    }

    private void CapNhatMoiTruong(DateTime bayGio)
    {
        if (_mqtt.MoiTruongCuoi is not { } mt) return;
        NhietDo = mt.NhietDo.ToString("0.0", Vi);
        DoAm = mt.DoAm.ToString("0", Vi);
        Gas = mt.Gas.ToString(Vi);
        (GasNhan, GasMau) = mt.TrangThaiGas switch
        {
            "AN_TOAN" => ("An toàn", "xanh"),
            "CANH_BAO" => ("Cảnh báo", "do"),
            "THONG_GIO" => ("Thông gió", "vang"),
            _ => ("", "xam"),
        };
        var qua = bayGio - mt.Luc;
        CapNhat = qua.TotalSeconds < 60 ? $"{Math.Max(0, (int)qua.TotalSeconds)} giây trước"
            : qua.TotalMinutes < 60 ? $"{(int)qua.TotalMinutes} phút trước"
            : mt.Luc.ToString("HH:mm", Vi);
    }

    public void Dispose()
    {
        _dongHo.Stop();
        _mqtt.TrangThaiDoi -= KhiTrangThaiDoi;
        _blynk.TrangThaiDoi -= KhiTrangThaiDoi;
    }
}

// Mot dong "nhan - gia tri" trong hop Chi tiet canh bao
public sealed record DongChiTiet(string Nhan, string GiaTri);
