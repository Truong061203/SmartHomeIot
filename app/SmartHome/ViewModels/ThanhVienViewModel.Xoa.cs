using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Xoa thanh vien (TV44, TV45) va toast co Hoan tac 6 giay (TV43).
// Bam Xoa chi an dong; het 6 giay, dong toast hoac roi man moi xoa that trong CSDL.
public sealed partial class ThanhVienViewModel
{
    private static readonly TimeSpan ThoiGianToast = TimeSpan.FromSeconds(6);

    private CancellationTokenSource? _huyToast;
    private Action? _hoanTac;
    private ThanhVienDongViewModel? _choXoa;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHoiXoa))]
    private ThanhVienDongViewModel? _dangHoiXoa;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoAdminCuoi))]
    private ThanhVienDongViewModel? _adminCuoi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoToast))]
    private string? _toastTieuDe;

    [ObservableProperty] private string _toastPhu = "";
    [ObservableProperty] private bool _toastCoHoanTac;
    [ObservableProperty] private double _toastConLai;

    public bool CoHoiXoa => DangHoiXoa != null;
    public bool CoAdminCuoi => AdminCuoi != null;
    public bool CoToast => ToastTieuDe != null;

    public void HoiXoa(ThanhVienDongViewModel dong)
    {
        if (LaAdminCuoi(dong)) AdminCuoi = dong;
        else DangHoiXoa = dong;
    }

    // Admin con hoat dong duy nhat (tinh ca nguoi dang cho xoa la da mat)
    private bool LaAdminCuoi(ThanhVienDongViewModel dong) =>
        dong.ThanhVien is { VaiTro: VaiTro.Admin, DangHoatDong: true }
        && !ConLai().Any(d => d != dong && d.ThanhVien is { VaiTro: VaiTro.Admin, DangHoatDong: true });

    [RelayCommand]
    private void HuyXoa() => DangHoiXoa = null;

    [RelayCommand]
    private void DongAdminCuoi() => AdminCuoi = null;

    [RelayCommand]
    private async Task XacNhanXoaAsync()
    {
        var dong = DangHoiXoa!;
        DangHoiXoa = null;
        await XoaThatAsync();
        HienToast($"Đã xoá {dong.HoTen}", "Ảnh khuôn mặt và tài khoản đã bị xoá.", () =>
        {
            _choXoa = null;
            CapNhatSoLieu();
            LocLai();
            DangChon = dong;
        });
        _choXoa = dong;
        CapNhatSoLieu();
        LocLai();
    }

    // Xoa that nguoi dang cho (neu co) roi tai lai bang
    private async Task XoaThatAsync()
    {
        var dong = _choXoa;
        if (dong is null) return;
        _choXoa = null;
        try
        {
            var kq = await _taiKhoan.XoaAsync(dong.ThanhVien.Id);
            if (kq == KetQuaQuanLy.AdminCuoi) Loi = $"Không xoá được {dong.HoTen}: đây là Admin duy nhất.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Xoá thành viên {TenDangNhap} thất bại", dong.ThanhVien.TenDangNhap);
            Loi = $"Không xoá được {dong.HoTen}, chi tiết đã ghi vào file log.";
        }
        await TaiLaiAsync();
    }

    [RelayCommand]
    private void HoanTac()
    {
        var hoanTac = _hoanTac;
        hoanTac?.Invoke();
        AnToast();
    }

    // Dong toast (bam x hoac het gio): nguoi dang cho xoa bi xoa that
    [RelayCommand]
    private void DongToast()
    {
        AnToast();
        _ = XoaThatAsync();
    }

    private void AnToast()
    {
        _huyToast?.Cancel();
        _hoanTac = null;
        ToastTieuDe = null;
    }

    // Toast moi thay toast cu: nguoi dang cho xoa (neu co) bi xoa that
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
