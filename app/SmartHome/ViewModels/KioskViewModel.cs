using System.Globalization;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Man Kiosk toan man hinh: chi xem camera chinh, khong dieu khien gi. Dong Kiosk khong tat camera.
// Khung mat, nguoi la, mo cua (1.1, 1.3-1.6) noi sau khi co nhan dien va MQTT.
public sealed partial class KioskViewModel : ViewModelBase, IDisposable
{
    private static readonly string[] TenThu =
        ["Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy"];

    private readonly ICameraService _camera;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _dongHo;
    private readonly VeKhungHinh _ve;
    private int _rong;
    private int _cao;

    public KioskViewModel(ICameraService camera)
    {
        _camera = camera;
        _dispatcher = Application.Current.Dispatcher;
        _ve = new VeKhungHinh(_dispatcher, anh => Hinh = anh);
        _camera.CoKhungHienThi += KhiCoKhung;
        _camera.TrangThaiThayDoi += KhiDoiTrangThai;
        TrangThai = _camera.TrangThai;

        _dongHo = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _dongHo.Tick += (_, _) => CapNhatMoiGiay();
        _dongHo.Start();
        CapNhatMoiGiay();
    }

    public event EventHandler? YeuCauDong;

    [ObservableProperty]
    private WriteableBitmap? _hinh;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHinh), nameof(TieuDe), nameof(PhuDe), nameof(ChuGiua))]
    private TrangThaiCamera _trangThai;

    [ObservableProperty] private string _gio = "";
    [ObservableProperty] private string _ngay = "";
    [ObservableProperty] private string _chipCamera = "";

    public bool CoHinh => TrangThai == TrangThaiCamera.CoHinh;

    public string TieuDe => TrangThai switch
    {
        TrangThaiCamera.CoHinh => "Sẵn sàng nhận diện",
        TrangThaiCamera.DangMo => "Đang mở camera…",
        _ => "Không tìm thấy camera",
    };

    public string PhuDe => TrangThai switch
    {
        TrangThaiCamera.CoHinh => "Đứng trước camera để mở cửa",
        TrangThaiCamera.DangMo => "Vui lòng chờ",
        _ => "Đang thử kết nối lại… Mở cửa bằng vân tay hoặc PIN",
    };

    // Chua co tim mat nen khi co hinh de trong ("Chua thay ai" them lai khi co nhan dien)
    public string ChuGiua => TrangThai switch
    {
        TrangThaiCamera.CoHinh => "",
        TrangThaiCamera.DangMo => "Đang mở camera…",
        _ => "Không tìm thấy camera",
    };

    [RelayCommand]
    private void Dong() => YeuCauDong?.Invoke(this, EventArgs.Empty);

    private void KhiCoKhung(object? sender, KhungHinh khung)
    {
        _rong = khung.Rong;
        _cao = khung.Cao;
        _ve.NhanKhung(khung);
    }

    private void KhiDoiTrangThai(object? sender, TrangThaiCamera trangThai) =>
        _dispatcher.InvokeAsync(() => TrangThai = trangThai);

    private void CapNhatMoiGiay()
    {
        var bayGio = DateTime.Now;
        Gio = bayGio.ToString("HH:mm", CultureInfo.InvariantCulture);
        Ngay = $"{TenThu[(int)bayGio.DayOfWeek]}, {bayGio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}";
        ChipCamera = CoHinh
            ? string.Create(CultureInfo.InvariantCulture, $"Camera đang chạy · {_rong}×{_cao} · {_camera.FpsThucTe:0} fps")
            : "Camera chưa có hình";
    }

    public void Dispose()
    {
        _dongHo.Stop();
        _camera.CoKhungHienThi -= KhiCoKhung;
        _camera.TrangThaiThayDoi -= KhiDoiTrangThai;
    }
}
