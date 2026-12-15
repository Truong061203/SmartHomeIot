using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Hop khoa / mo khoa tai khoan (TV16, TV17) va dat lai mat khau (TV23).
public sealed partial class ThanhVienViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHoiKhoa), nameof(TieuDeKhoa), nameof(NoiDungKhoa), nameof(NutKhoa))]
    private ThanhVienDongViewModel? _dangHoiKhoa;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHoiMatKhau), nameof(TieuDeMatKhau), nameof(GhiChuMatKhau))]
    private ThanhVienDongViewModel? _dangDatMatKhau;

    [ObservableProperty] private string _matKhauMoi = "";
    [ObservableProperty] private string _matKhauNhapLai = "";
    [ObservableProperty] private string _loiMatKhau = "";

    public bool CoHoiKhoa => DangHoiKhoa != null;
    public bool CoHoiMatKhau => DangDatMatKhau != null;

    public string TieuDeKhoa => DangHoiKhoa is { BiKhoa: true } d
        ? $"Mở khóa tài khoản của {d.HoTen}?" : $"Khóa tài khoản của {DangHoiKhoa?.HoTen}?";

    public string NoiDungKhoa => DangHoiKhoa is { BiKhoa: true } d
        ? $"{d.HoTen} đăng nhập lại được bằng tài khoản {d.ThanhVien.TenDangNhap} với mật khẩu cũ. Số lần nhập sai về 0. Quyền và ảnh khuôn mặt giữ nguyên."
        : $"{DangHoiKhoa?.HoTen} sẽ không đăng nhập được app. Nhận diện khuôn mặt ở kiosk giữ nguyên theo quyền “Mở cửa bằng mặt”. Có thể mở khóa lại bất cứ lúc nào.";

    public string NutKhoa => DangHoiKhoa is { BiKhoa: true } ? "Mở khóa" : "Khóa";
    public string TieuDeMatKhau => $"Đặt lại mật khẩu của {DangDatMatKhau?.HoTen}";
    public string GhiChuMatKhau => $"{DangDatMatKhau?.HoTen} phải đăng nhập lại ở các máy khác.";

    public void HoiKhoa(ThanhVienDongViewModel dong)
    {
        if (!dong.BiKhoa && LaAdminCuoi(dong))
        {
            Loi = $"Không khóa được {dong.HoTen}: đây là Admin duy nhất.";
            return;
        }
        DangHoiKhoa = dong;
    }

    [RelayCommand]
    private void HuyKhoa() => DangHoiKhoa = null;

    [RelayCommand]
    private Task XacNhanKhoaAsync() => ChayAsync(async () =>
    {
        var dong = DangHoiKhoa!;
        DangHoiKhoa = null;
        bool moKhoa = dong.BiKhoa;
        var kq = await _taiKhoan.DatHoatDongAsync(dong.ThanhVien.Id, moKhoa);
        if (kq == KetQuaQuanLy.AdminCuoi)
        {
            Loi = $"Không khóa được {dong.HoTen}: đây là Admin duy nhất.";
            return;
        }
        Loi = null;
        HienToast(moKhoa ? $"Đã mở khóa tài khoản {dong.HoTen}" : $"Đã khóa tài khoản {dong.HoTen}", "", null);
        await TaiLaiAsync();
    }, "Không đổi được trạng thái tài khoản.");

    public void HoiDatLaiMatKhau(ThanhVienDongViewModel dong)
    {
        MatKhauMoi = "";
        MatKhauNhapLai = "";
        LoiMatKhau = "";
        DangDatMatKhau = dong;
    }

    [RelayCommand]
    private void HuyMatKhau()
    {
        MatKhauMoi = "";
        MatKhauNhapLai = "";
        DangDatMatKhau = null;
    }

    [RelayCommand]
    private Task XacNhanMatKhauAsync() => ChayAsync(async () =>
    {
        var dong = DangDatMatKhau!;
        if (MatKhauMoi != MatKhauNhapLai)
        {
            LoiMatKhau = "Hai lần nhập mật khẩu không khớp.";
            return;
        }
        var kq = await _taiKhoan.DatLaiMatKhauAsync(dong.ThanhVien.Id, MatKhauMoi);
        if (kq == KetQuaQuanLy.MatKhauNgan)
        {
            LoiMatKhau = "Mật khẩu cần ít nhất 8 ký tự.";
            return;
        }
        HuyMatKhau();
        HienToast($"Đã đặt lại mật khẩu của {dong.HoTen}", "", null);
        await TaiLaiAsync();
    }, "Không đặt lại được mật khẩu.");
}
