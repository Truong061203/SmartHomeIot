using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Cua so dang nhap. CSDL chua co Admin thi chuyen sang che do "Tao tai khoan Admin" (lan chay dau).
// Dang nhap xong goi IPhienDangNhap.Dat, App nghe su kien ThayDoi de mo Shell.
public sealed partial class DangNhapViewModel(
    ITaiKhoanService taiKhoan,
    IPhienDangNhap phien,
    INhanDienService nhanDien,
    IChongDoanMatKhau chongDoan,
    ILogger<DangNhapViewModel> logger) : ViewModelBase(logger)
{
    private const string SaiDangNhap = "Sai tên đăng nhập hoặc mật khẩu";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDe), nameof(PhuDe), nameof(ChuNut))]
    private bool _cheDoTaoAdmin;

    [ObservableProperty] private string _hoTen = "";
    [ObservableProperty] private string _tenDangNhap = "";
    [ObservableProperty] private string _matKhau = "";
    [ObservableProperty] private string _nhapLaiMatKhau = "";
    [ObservableProperty] private bool _hienMatKhau;

    public string TieuDe => CheDoTaoAdmin ? "Tạo tài khoản Admin" : "SmartHome";

    public string PhuDe => CheDoTaoAdmin
        ? "Lần chạy đầu: tạo tài khoản quản trị để bắt đầu"
        : "Đăng nhập để quản lý ngôi nhà";

    public string ChuNut => CheDoTaoAdmin ? "Tạo tài khoản" : "Đăng nhập";

    // Chip trang thai cuoi man. ESP32/MQTT chua co MqttService (B14) nen luon "chua ket noi".
    [ObservableProperty] private bool _nhanDienSanSang;

    // App goi truoc khi hien cua so: chon che do theo CSDL
    public Task KhoiTaoAsync() => ChayAsync(async () =>
    {
        NhanDienSanSang = nhanDien.SanSang;
        CheDoTaoAdmin = !await taiKhoan.CoAdminAsync();
    }, "Không đọc được CSDL tài khoản.");

    [RelayCommand]
    private Task XacNhanAsync() => ChayAsync(CheDoTaoAdmin ? TaoAdminAsync : DangNhapAsync);

    private async Task DangNhapAsync()
    {
        int giay = chongDoan.GiayKhoaConLai(TenDangNhap);
        if (giay > 0)
        {
            MatKhau = "";
            Loi = $"Nhập sai nhiều lần. Thử lại sau {giay} giây";
            return;
        }

        var nguoi = await taiKhoan.DangNhapAsync(TenDangNhap, MatKhau);
        MatKhau = "";
        if (nguoi is null)
        {
            chongDoan.GhiSai(TenDangNhap);
            giay = chongDoan.GiayKhoaConLai(TenDangNhap);
            Loi = giay > 0 ? $"Nhập sai nhiều lần. Thử lại sau {giay} giây" : SaiDangNhap;
            return;
        }
        chongDoan.GhiDung(TenDangNhap);
        phien.Dat(nguoi);
    }

    private async Task TaoAdminAsync()
    {
        if (MatKhau != NhapLaiMatKhau)
        {
            Loi = "Hai mật khẩu không khớp";
            return;
        }

        var tt = new ThongTinTaiKhoan(TenDangNhap.Trim(), MatKhau, HoTen.Trim(), VaiTro.Admin, DuocMoCua: true);
        var kq = await taiKhoan.TaoAsync(tt);
        if (!kq.ThanhCong)
        {
            Loi = ThongBao(kq.Loi!.Value);
            return;
        }

        NhapLaiMatKhau = "";
        await DangNhapAsync();
    }

    private static string ThongBao(LoiTaiKhoan loi) => loi switch
    {
        LoiTaiKhoan.TenKhongHopLe => "Tên đăng nhập 3–24 ký tự, chỉ gồm a–z, 0–9, _",
        LoiTaiKhoan.TrungTen => "Tên đăng nhập đã có",
        LoiTaiKhoan.MatKhauNgan => "Mật khẩu tối thiểu 8 ký tự",
        LoiTaiKhoan.ThieuHoTen => "Nhập họ tên",
        _ => "Không tạo được tài khoản",
    };
}
