using SmartHome.Helpers;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Models;

namespace SmartHome.ViewModels;

public enum TrangThaiMat
{
    HopLe,
    NgungNhanDien,
    ChuaCoAnh,
}

// Mot dong trong bang thanh vien, kem menu ... (thiet ke TV10, TV15).
public sealed partial class ThanhVienDongViewModel : ObservableObject
{
    private readonly ThanhVienViewModel _trang;
    // Nguoi trung mat; null khi khong trung ai
    private readonly MauKhuonMat? _trungVoi;

    public ThanhVienDongViewModel(ThanhVien thanhVien, int stt, ThanhVienViewModel trang, MauKhuonMat? trungVoi = null)
    {
        _trungVoi = trungVoi;
        ThanhVien = thanhVien;
        Stt = stt;
        _trang = trang;
        TrangThaiMat = thanhVien.SoAnh == 0 ? TrangThaiMat.ChuaCoAnh
            : thanhVien.DuocMoCua && trungVoi is null ? TrangThaiMat.HopLe : TrangThaiMat.NgungNhanDien;
    }

    public ThanhVien ThanhVien { get; }
    public int Stt { get; }
    public TrangThaiMat TrangThaiMat { get; }

    // Anh dai dien (01.jpg) cho khung chi tiet; doc 1 lan, OnLoad de khong khoa file
    public BitmapImage? AnhDaiDien => _anh ??= DocAnh();

    private BitmapImage? _anh;

    private BitmapImage? DocAnh() => DocAnhFile.Doc(CoAnh ? _trang.DuongDanAnh(ThanhVien) : null);

    public string HoTen => ThanhVien.HoTen;
    // Chu cai dau cua ten (tu cuoi cung trong ho ten)
    public string ChuCai => HoTen.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [.., var ten]
        ? ten[..1].ToUpperInvariant() : "?";
    public bool CoTaiKhoan => ThanhVien.CoMatKhau;
    public bool BiKhoa => !ThanhVien.DangHoatDong;
    public string TaiKhoanHienThi => CoTaiKhoan ? ThanhVien.TenDangNhap : "Không có";
    public bool CoAnh => ThanhVien.SoAnh > 0;

    public string VaiTroText => ThanhVien.VaiTro switch
    {
        VaiTro.Admin => "Admin",
        VaiTro.ThanhVien => "Thành viên",
        _ => "Khách",
    };

    public string PhuDe => CoTaiKhoan ? $"{VaiTroText} · {ThanhVien.TenDangNhap}" : VaiTroText;

    public bool TrungMat => CoAnh && _trungVoi != null;

    // Nguoi trung mat dang trong 6 giay cho hoan tac xoa; mau mat that chi nap lai sau khi xoa xong
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDeTrungMat), nameof(MoTaMat))]
    private bool _nguoiTrungChoXoa;

    public void CapNhatChoXoa(int? idChoXoa) =>
        NguoiTrungChoXoa = _trungVoi != null && _trungVoi.NguoiDungId == idChoXoa;

    public string TieuDeTrungMat => NguoiTrungChoXoa
        ? $"Đang chờ xóa {_trungVoi?.HoTen}" : $"Trùng khuôn mặt với {_trungVoi?.HoTen}";

    public string NhanMat => TrangThaiMat switch
    {
        _ when TrungMat => "Trùng mặt",
        TrangThaiMat.HopLe => "Hợp lệ",
        TrangThaiMat.NgungNhanDien => "Ngừng nhận diện",
        _ => "Chưa có ảnh",
    };

    public string MoTaMat => TrangThaiMat switch
    {
        TrangThaiMat.HopLe => "Ảnh đạt chất lượng, đang nhận diện ở kiosk.",
        _ when NguoiTrungChoXoa => "Nhận diện sẽ bật lại sau khi xóa xong.",
        _ when TrungMat => "Cả hai tài khoản tạm ngừng nhận diện. "
            + "Hãy đăng ký lại ảnh cho người có ảnh sai, hoặc xóa hồ sơ thừa.",
        TrangThaiMat.NgungNhanDien => "Đã tắt “Mở cửa bằng mặt”. Ảnh vẫn được giữ.",
        _ => "Chưa có ảnh khuôn mặt nên chưa nhận diện được. Đăng ký ảnh để bật.",
    };

    // Chua co log nhan dien theo nguoi (B8), tam de trong
    public string LanNhanDien { get; } = "—";
    public string SoAnhText => CoAnh ? "Đã có" : "Chưa có";
    public string MoCuaText => ThanhVien.DuocMoCua ? "Có" : "Không";
    public string NutAnh => CoAnh ? "Đăng ký lại ảnh" : "Đăng ký ảnh";
    public string NhanKhoa => BiKhoa ? "Mở khóa tài khoản" : "Khóa tài khoản";

    [ObservableProperty]
    private bool _dangChon;

    [ObservableProperty]
    private bool _menuMo;

    [RelayCommand]
    private void Chon() => _trang.DangChon = this;

    [RelayCommand]
    private void Sua()
    {
        MenuMo = false;
        _trang.MoSua(this);
    }

    [RelayCommand]
    private void DangKyLaiAnh()
    {
        MenuMo = false;
        _trang.MoDangKyAnh(this);
    }

    [RelayCommand]
    private void DatLaiMatKhau()
    {
        MenuMo = false;
        _trang.HoiDatLaiMatKhau(this);
    }

    // Khoa chi co nghia khi co tai khoan dang nhap
    [RelayCommand(CanExecute = nameof(CoTaiKhoan))]
    private void DoiKhoa()
    {
        MenuMo = false;
        _trang.HoiKhoa(this);
    }

    [RelayCommand]
    private void Xoa()
    {
        MenuMo = false;
        _trang.HoiXoa(this);
    }
}
