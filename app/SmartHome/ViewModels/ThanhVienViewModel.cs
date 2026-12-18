using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

public enum BoLocThanhVien
{
    TatCa,
    HopLe,
    ChuaCoAnh,
    NgungNhanDien,
    BiKhoa,
}

// Man Thanh vien (thiet ke TV10): bang, o tim, loc, khung chi tiet ben phai.
// Hop Them / Sua o .Hop.cs, hop xac nhan (khoa, dat lai mat khau) o .HoiXacNhan.cs, xoa + toast o .Xoa.cs.
public sealed partial class ThanhVienViewModel : ViewModelBase, IDisposable
{
    private readonly ITaiKhoanService _taiKhoan;
    private readonly IKhuonMatService _khuonMat;
    private readonly Func<ThamSoHopThanhVien, ThemSuaThanhVienViewModel> _taoHop;
    private readonly Func<ThanhVien, DangKyAnhViewModel> _taoDangKyAnh;
    private List<ThanhVienDongViewModel> _tatCa = [];

    public ThanhVienViewModel(ITaiKhoanService taiKhoan, IKhuonMatService khuonMat,
        Func<ThamSoHopThanhVien, ThemSuaThanhVienViewModel> taoHop,
        Func<ThanhVien, DangKyAnhViewModel> taoDangKyAnh, ILogger<ThanhVienViewModel> logger)
        : base(logger)
    {
        _taiKhoan = taiKhoan;
        _khuonMat = khuonMat;
        _taoHop = taoHop;
        _taoDangKyAnh = taoDangKyAnh;
        _ = TaiLaiAsync();
    }

    [ObservableProperty]
    private IReadOnlyList<ThanhVienDongViewModel> _dongHienThi = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocTatCa), nameof(LocHopLe), nameof(LocChuaCoAnh), nameof(LocNgung), nameof(LocBiKhoa))]
    private BoLocThanhVien _boLoc;

    [ObservableProperty] private string _tuKhoa = "";
    [ObservableProperty] private string _tomTat = "";
    [ObservableProperty] private string _nhanTatCa = "";
    [ObservableProperty] private string _nhanHopLe = "";
    [ObservableProperty] private string _nhanChuaCoAnh = "";
    [ObservableProperty] private string _nhanNgung = "";
    [ObservableProperty] private string _nhanBiKhoa = "";
    [ObservableProperty] private string _chanTrai = "";
    [ObservableProperty] private string _dongTrong = "";
    [ObservableProperty] private bool _bangTrong;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoChon))]
    private ThanhVienDongViewModel? _dangChon;

    public bool CoChon => DangChon != null;
    public bool LocTatCa => BoLoc == BoLocThanhVien.TatCa;
    public bool LocHopLe => BoLoc == BoLocThanhVien.HopLe;
    public bool LocChuaCoAnh => BoLoc == BoLocThanhVien.ChuaCoAnh;
    public bool LocNgung => BoLoc == BoLocThanhVien.NgungNhanDien;
    public bool LocBiKhoa => BoLoc == BoLocThanhVien.BiKhoa;

    [RelayCommand]
    private void ChonLoc(BoLocThanhVien loc) => BoLoc = loc;

    [RelayCommand]
    private void BoChon() => DangChon = null;

    partial void OnBoLocChanged(BoLocThanhVien value) => LocLai();
    partial void OnTuKhoaChanged(string value) => LocLai();

    partial void OnDangChonChanged(ThanhVienDongViewModel? oldValue, ThanhVienDongViewModel? newValue)
    {
        if (oldValue != null) oldValue.DangChon = false;
        if (newValue != null) newValue.DangChon = true;
    }

    // Tai lai tu CSDL, giu dong dang chon theo Id. Nap lai mau mat vi khoa, xoa, doi quyen mo cua deu doi mau.
    private async Task TaiLaiAsync()
    {
        try
        {
            await _khuonMat.NapMauAsync();
            var ds = await _taiKhoan.DanhSachAsync();
            int? idChon = DangChon?.ThanhVien.Id;
            var trung = _khuonMat.CacNguoiTrung;
            _tatCa = ds.Select((tv, i) => new ThanhVienDongViewModel(tv, i + 1, this, trung.GetValueOrDefault(tv.Id))).ToList();
            CapNhatSoLieu();
            LocLai();
            DangChon = DongHienThi.FirstOrDefault(d => d.ThanhVien.Id == idChon) ?? (DongHienThi.Count > 0 ? DongHienThi[0] : null);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Tải danh sách thành viên thất bại");
            Loi = "Không tải được danh sách thành viên.";
        }
    }

    private IEnumerable<ThanhVienDongViewModel> ConLai() =>
        _tatCa.Where(d => d.ThanhVien.Id != _choXoa?.ThanhVien.Id);

    // Goi moi khi _tatCa hoac _choXoa doi
    private void CapNhatSoLieu()
    {
        foreach (var d in _tatCa) d.CapNhatChoXoa(_choXoa?.ThanhVien.Id);
        var ds = ConLai().ToList();
        int nhanDien = ds.Count(d => d.TrangThaiMat == TrangThaiMat.HopLe);
        TomTat = $"{ds.Count} người · {nhanDien} nhận diện được";
        NhanTatCa = $"Tất cả · {ds.Count}";
        NhanHopLe = $"Hợp lệ · {nhanDien}";
        NhanChuaCoAnh = $"Chưa có ảnh · {ds.Count(d => d.TrangThaiMat == TrangThaiMat.ChuaCoAnh)}";
        NhanNgung = $"Ngừng nhận diện · {ds.Count(d => d.TrangThaiMat == TrangThaiMat.NgungNhanDien)}";
        NhanBiKhoa = $"Bị khóa · {ds.Count(d => d.BiKhoa)}";
    }

    private void LocLai()
    {
        string tu = TuKhoa.Trim();
        var ds = ConLai().Where(d => BoLoc switch
        {
            BoLocThanhVien.HopLe => d.TrangThaiMat == TrangThaiMat.HopLe,
            BoLocThanhVien.ChuaCoAnh => d.TrangThaiMat == TrangThaiMat.ChuaCoAnh,
            BoLocThanhVien.NgungNhanDien => d.TrangThaiMat == TrangThaiMat.NgungNhanDien,
            BoLocThanhVien.BiKhoa => d.BiKhoa,
            _ => true,
        });
        if (tu.Length > 0)
        {
            ds = ds.Where(d => d.HoTen.Contains(tu, StringComparison.CurrentCultureIgnoreCase)
                || d.ThanhVien.TenDangNhap.Contains(tu, StringComparison.OrdinalIgnoreCase));
        }
        DongHienThi = ds.ToList();
        int tong = ConLai().Count();
        BangTrong = DongHienThi.Count == 0;
        DongTrong = tong == 0 ? "Chưa có thành viên nào. Bấm “Thêm thành viên” để thêm." : "Không có thành viên nào khớp.";
        ChanTrai = DongHienThi.Count == 0 ? $"Hiển thị 0 / {tong} người" : $"Hiển thị 1–{DongHienThi.Count} / {tong} người";
        if (DangChon != null && !DongHienThi.Contains(DangChon)) DangChon = null;
    }

    public void Dispose()
    {
        // Roi man khi con cho xoa: xoa that luon, khong cho hoan tac nua
        _huyToast?.Cancel();
        _huyToast?.Dispose();
        _ = XoaThatAsync();
        _ = DangKyAnh?.DongXemTruocAsync();
    }
}
