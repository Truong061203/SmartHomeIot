using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SmartHome.ViewModels;

// Hop xoa (phai go dung ten) va toast goc phai duoi co Hoan tac trong 6 giay.
public sealed partial class CameraViewModel
{
    private static readonly TimeSpan ThoiGianToast = TimeSpan.FromSeconds(6);

    private CancellationTokenSource? _huyToast;
    private Action? _hoanTac;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHoiXoa), nameof(TieuDeXoa), nameof(NhanNhapTen))]
    [NotifyCanExecuteChangedFor(nameof(XacNhanXoaCommand))]
    private CameraDongViewModel? _dangHoiXoa;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(XacNhanXoaCommand))]
    private string _tenNhapXoa = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoToast))]
    private string? _toastTieuDe;

    [ObservableProperty] private string _toastPhu = "";
    [ObservableProperty] private bool _toastCoHoanTac;
    [ObservableProperty] private double _toastConLai;

    public bool CoHoiXoa => DangHoiXoa != null;
    public bool CoToast => ToastTieuDe != null;
    public string TieuDeXoa => $"Xoá camera {DangHoiXoa?.Ten}?";
    public string NhanNhapTen => $"Nhập “{DangHoiXoa?.Ten}” để xác nhận";

    public void HoiXoa(CameraDongViewModel dong)
    {
        TenNhapXoa = "";
        DangHoiXoa = dong;
    }

    [RelayCommand]
    private void HuyXoa() => DangHoiXoa = null;

    private bool TenNhapKhop() => DangHoiXoa != null && TenNhapXoa.Trim() == DangHoiXoa.Ten;

    [RelayCommand(CanExecute = nameof(TenNhapKhop))]
    private void XacNhanXoa()
    {
        var camera = DangHoiXoa!.Camera;
        DangHoiXoa = null;
        if (!_danhSach.Xoa(camera, out int viTri))
        {
            Loi = "Camera đang bật, tắt camera trước khi xoá.";
            return;
        }
        HienToast($"Đã xoá camera {camera.Ten}", "Lịch sử nhận diện vẫn được giữ.",
            () => _danhSach.HoanTacXoa(camera, viTri));
    }

    [RelayCommand]
    private void HoanTac()
    {
        var hoanTac = _hoanTac;
        DongToast();
        hoanTac?.Invoke();
    }

    [RelayCommand]
    private void DongToast()
    {
        _huyToast?.Cancel();
        _hoanTac = null;
        ToastTieuDe = null;
    }

    private void HienToast(string tieuDe, string phu, Action? hoanTac)
    {
        DongToast();
        _huyToast?.Dispose();
        _huyToast = new CancellationTokenSource();
        ToastTieuDe = tieuDe;
        ToastPhu = phu;
        ToastCoHoanTac = hoanTac != null;
        _hoanTac = hoanTac;
        _ = DemNguocToastAsync(_huyToast.Token);
    }

    // Chay tren thread giao dien; thanh dem nguoc o day toast co lai theo ToastConLai
    private async Task DemNguocToastAsync(CancellationToken token)
    {
        var dongHo = Stopwatch.StartNew();
        while (dongHo.Elapsed < ThoiGianToast)
        {
            ToastConLai = 1 - dongHo.Elapsed / ThoiGianToast;
            await Task.Delay(50, CancellationToken.None);
            if (token.IsCancellationRequested) return;
        }
        DongToast();
    }
}
