using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.Windows.Media.Imaging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

public sealed record ThamSoHopThanhVien(ThanhVien? DangSua);

// Noi dung toast sau khi luu; Id de chon lai dong vua them / sua
public sealed record KetQuaHopThanhVien(int Id, string TieuDe, string Phu, bool MoDangKyAnh = false);

public sealed record LuaChonVaiTro(VaiTro VaiTro, string Nhan)
{
    // Khung chon cua ComboCompact hien ToString, khong theo DisplayMemberPath
    public override string ToString() => Nhan;
}

// Hop Them / Sua thanh vien (TV21, TV22), hoi bo thong tin dang nhap (TV24).
// Anh khuon mat: Them thi luu truoc roi tu mo hop dang ky anh (can Id).
public sealed partial class ThemSuaThanhVienViewModel : ViewModelBase
{
    private readonly ITaiKhoanService _taiKhoan;
    private readonly IKhuonMatService _khuonMat;
    private readonly ThanhVien? _dangSua;

    public ThemSuaThanhVienViewModel(ThamSoHopThanhVien thamSo, ITaiKhoanService taiKhoan,
        IKhuonMatService khuonMat, ILogger<ThemSuaThanhVienViewModel> logger)
        : base(logger)
    {
        _taiKhoan = taiKhoan;
        _khuonMat = khuonMat;
        _dangSua = thamSo.DangSua;
        _vaiTroChon = CacVaiTro[1];
        if (_dangSua != null)
        {
            _hoTen = _dangSua.HoTen;
            _tenDangNhap = _dangSua.TenDangNhap;
            _duocMoCua = _dangSua.DuocMoCua;
            _vaiTroChon = CacVaiTro.First(v => v.VaiTro == _dangSua.VaiTro);
        }
    }

    public event EventHandler<KetQuaHopThanhVien?>? Dong;
    public event EventHandler? YeuCauDangKyAnh;

    public ThanhVien? ThanhVienDangSua => _dangSua;

    // Anh hien tai (01.jpg); null khi them moi hoac chua dang ky
    public BitmapImage? AnhDaiDien => _dangSua is null ? null
        : DocAnhFile.Doc(_khuonMat.DuongDanAnhDaiDien(_dangSua.TenDangNhap));

    public void LamMoiAnh() => OnPropertyChanged(nameof(AnhDaiDien));

    // Sua: mo ngay hop dang ky anh. Them: luu thanh vien truoc, roi man danh sach tu mo hop dang ky anh
    [RelayCommand]
    private Task DangKyAnhAsync()
    {
        if (LaSua) YeuCauDangKyAnh?.Invoke(this, EventArgs.Empty);
        else return LuuVaMoAnhAsync(true);
        return Task.CompletedTask;
    }

    public IReadOnlyList<LuaChonVaiTro> CacVaiTro { get; } =
    [
        new(VaiTro.Admin, "Admin"),
        new(VaiTro.ThanhVien, "Thành viên"),
        new(VaiTro.Khach, "Khách"),
    ];

    public bool LaSua => _dangSua != null;
    public bool LaThem => !LaSua;
    public string TieuDe => LaSua ? "Sửa thành viên" : "Thêm thành viên";

    [ObservableProperty] private string _hoTen = "";
    [ObservableProperty] private LuaChonVaiTro _vaiTroChon;
    [ObservableProperty] private string _tenDangNhap = "";
    [ObservableProperty] private string _matKhau = "";
    [ObservableProperty] private bool _duocMoCua = true;
    [ObservableProperty] private bool _hienMatKhau;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NoiDungHoiBo))]
    private bool _hoiBo;

    public string NoiDungHoiBo => $"Thông tin của “{(HoTen.Trim().Length > 0 ? HoTen.Trim() : "thành viên mới")}” chưa lưu sẽ mất.";

    // Bam Huy / X: da nhap gi thi hoi lai truoc khi bo (TV24)
    [RelayCommand]
    private void Huy()
    {
        if (DaNhap()) HoiBo = true;
        else Dong?.Invoke(this, null);
    }

    [RelayCommand]
    private void TiepTucNhap() => HoiBo = false;

    [RelayCommand]
    private void Bo()
    {
        HoiBo = false;
        MatKhau = "";
        Dong?.Invoke(this, null);
    }

    private bool DaNhap() => _dangSua is null
        ? HoTen.Trim().Length > 0 || TenDangNhap.Trim().Length > 0 || MatKhau.Length > 0
        : HoTen.Trim() != _dangSua.HoTen || VaiTroChon.VaiTro != _dangSua.VaiTro || DuocMoCua != _dangSua.DuocMoCua;

    [RelayCommand]
    private Task LuuAsync() => LuuVaMoAnhAsync(false);

    private Task LuuVaMoAnhAsync(bool moAnh) => ChayAsync(async () =>
    {
        var ketQua = _dangSua is null ? await ThemAsync(moAnh) : await SuaAsync(_dangSua);
        if (ketQua is null) return;
        MatKhau = "";
        Dong?.Invoke(this, ketQua);
    }, "Không lưu được thành viên, chi tiết đã ghi vào file log.");

    private async Task<KetQuaHopThanhVien?> ThemAsync(bool moAnh)
    {
        string hoTen = HoTen.Trim();
        var tt = new ThongTinTaiKhoan(TenDangNhap.Trim().ToLowerInvariant(), MatKhau, hoTen, VaiTroChon.VaiTro, DuocMoCua);
        var kq = await _taiKhoan.TaoAsync(tt);
        if (kq.Loi is { } loi)
        {
            Loi = ThongBaoLoi(loi, tt.TenDangNhap);
            return null;
        }
        return new KetQuaHopThanhVien(kq.Id!.Value, $"Đã thêm {hoTen}", "Chưa có ảnh khuôn mặt, đăng ký ảnh để nhận diện.", moAnh);
    }

    private async Task<KetQuaHopThanhVien?> SuaAsync(ThanhVien cu)
    {
        string hoTen = HoTen.Trim();
        var kq = await _taiKhoan.SuaAsync(new ThongTinSuaThanhVien(cu.Id, hoTen, VaiTroChon.VaiTro, DuocMoCua));
        Loi = kq switch
        {
            KetQuaQuanLy.ThieuHoTen => "Nhập họ và tên.",
            KetQuaQuanLy.AdminCuoi => "Đây là Admin duy nhất, không đổi vai trò được.",
            KetQuaQuanLy.AdminThieuMatKhau => "Admin cần mật khẩu để đăng nhập app. Đặt mật khẩu cho người này trước (menu ⋯ → Đặt lại mật khẩu).",
            KetQuaQuanLy.KhongTimThay => "Không tìm thấy thành viên, có thể đã bị xoá.",
            _ => null,
        };
        return Loi is null ? new KetQuaHopThanhVien(cu.Id, $"Đã lưu thay đổi của {hoTen}", "") : null;
    }

    private string ThongBaoLoi(LoiTaiKhoan loi, string ten) => loi switch
    {
        LoiTaiKhoan.TenKhongHopLe => "Tên đăng nhập 3–24 ký tự, chỉ gồm a-z, 0-9, _.",
        LoiTaiKhoan.TrungTen => $"Tên đăng nhập “{ten}” đã được dùng",
        LoiTaiKhoan.MatKhauNgan when VaiTroChon.VaiTro == VaiTro.Admin && MatKhau.Length == 0
            => "Admin cần mật khẩu để đăng nhập app (≥ 8 ký tự).",
        LoiTaiKhoan.MatKhauNgan => "Mật khẩu cần ít nhất 8 ký tự.",
        _ => "Nhập họ và tên.",
    };
}
