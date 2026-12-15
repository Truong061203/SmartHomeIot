using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.ViewModels;

// Gom cac dich vu camera cho hop dang ky anh (giu constructor duoi 4 tham so nghiep vu)
public sealed record NguonXemTruoc(IDanhSachCameraService DanhSach, ICameraService CameraChinh, Func<ICameraService> TaoCamera,
    INguonCameraService DoWebcam);

public sealed record LuaChonCamera(CameraNguon Nguon, bool KhongThay = false)
{
    // Khung chon cua ComboCompact hien ToString
    public override string ToString() => KhongThay ? $"{Nguon.Ten} (không thấy)" : Nguon.Ten;
}

// Khung xem truoc cua hop dang ky anh. Camera dang chay o man Camera thi xem chung
// (webcam DirectShow chi cho mot ben mo), camera khac thi mo rieng va tat khi dong hop.
public sealed partial class DangKyAnhViewModel
{
    private readonly IDanhSachCameraService _danhSach;
    private readonly ICameraService _cameraChinh;
    private readonly Func<ICameraService> _taoCamera;
    private readonly INguonCameraService _doWebcam;
    private readonly Dispatcher _dispatcher;
    private ICameraService? _xemTruoc;
    private bool _xemTruocRieng;
    private VeKhungHinh? _ve;
    // Khung moi nhat tu CoKhungNhanDien (moi khung mot mang moi nen giu lai duoc)
    private volatile KhungHinh? _khungCuoi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KhongCoCamera), nameof(CoCamera), nameof(ChuXemTruoc))]
    private IReadOnlyList<LuaChonCamera> _cacCamera = [];

    [ObservableProperty]
    private bool _dangDoCamera;

    public bool KhongCoCamera => CacCamera.Count == 0;
    public bool CoCamera => !KhongCoCamera;

    [ObservableProperty]
    private LuaChonCamera? _cameraChon;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HienHinh), nameof(CoChuXemTruoc))]
    private WriteableBitmap? _hinh;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HienHinh), nameof(CoChuXemTruoc), nameof(ChuXemTruoc))]
    private TrangThaiCamera _trangThaiXemTruoc;

    public bool HienHinh => Hinh != null && TrangThaiXemTruoc == TrangThaiCamera.CoHinh;
    public bool CoChuXemTruoc => !HienHinh;

    public string ChuXemTruoc => KhongCoCamera ? "Không tìm thấy camera. Cắm webcam hoặc chọn ảnh từ máy."
        : TrangThaiXemTruoc switch
        {
            TrangThaiCamera.MatHinh => "Mất kết nối camera · đang thử kết nối lại…",
            TrangThaiCamera.DaTat => CameraChon?.KhongThay == true ? "Camera này đang không cắm vào máy. Chọn camera khác hoặc bấm Dò lại." : "Camera đang tắt",
            _ => "Đang mở camera…",
        };

    // Camera trong Cai dat + webcam Windows dang thay (chua co trong Cai dat thi them tam, khong luu).
    // Webcam da luu nhung dang rut khoi may thi ghi "(không thấy)".
    private async Task KhoiTaoCameraAsync()
    {
        DangDoCamera = true;
        try
        {
            var thay = await Task.Run(_doWebcam.TimWebcam);
            var ds = new List<LuaChonCamera>();
            foreach (var c in _danhSach.DanhSach)
            {
                bool mat = c.Loai == LoaiNguonCamera.Webcam && !string.IsNullOrEmpty(c.DuongDanThietBi)
                    && !thay.Any(w => w.DuongDan == c.DuongDanThietBi);
                ds.Add(new LuaChonCamera(c, mat));
            }
            foreach (var w in thay.Where(w => !_danhSach.DanhSach.Any(c => c.DuongDanThietBi == w.DuongDan)))
            {
                ds.Add(new LuaChonCamera(new CameraNguon
                {
                    Ten = w.Ten, Loai = LoaiNguonCamera.Webcam, Nguon = w.ChiSo.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    DuongDanThietBi = w.DuongDan,
                }, false));
            }
            var cu = CameraChon?.Nguon.Id;
            CacCamera = ds;
            CameraChon = ds.FirstOrDefault(c => c.Nguon.Id == cu && !c.KhongThay)
                ?? ds.FirstOrDefault(c => c.Nguon.DangBat && !c.KhongThay)
                ?? ds.FirstOrDefault(c => !c.KhongThay)
                ?? ds.FirstOrDefault();
        }
        finally
        {
            DangDoCamera = false;
        }
    }

    [RelayCommand]
    private Task DoLaiCamera() => ChayAsync(KhoiTaoCameraAsync);

    partial void OnCameraChonChanged(LuaChonCamera? value) => _ = MoXemTruocAsync();

    private async Task MoXemTruocAsync()
    {
        await DongXemTruocAsync();
        var chon = CameraChon;
        if (chon is null || chon.KhongThay) return;

        // Nguon dang bat chinh la nguon camera chinh dang chay
        _xemTruocRieng = !chon.Nguon.DangBat;
        _xemTruoc = _xemTruocRieng ? _taoCamera() : _cameraChinh;
        _ve = new VeKhungHinh(_dispatcher, anh => Hinh = anh);
        _xemTruoc.CoKhungHienThi += KhiCoKhung;
        _xemTruoc.CoKhungNhanDien += KhiCoKhungNhanDien;
        _xemTruoc.TrangThaiThayDoi += KhiDoiTrangThai;
        if (_xemTruocRieng) _xemTruoc.Bat(BanSao(chon.Nguon));
        TrangThaiXemTruoc = _xemTruoc.TrangThai;
        ChupCommand.NotifyCanExecuteChanged();
    }

    // Goi khi dong hop hoac roi man Thanh vien
    public async Task DongXemTruocAsync()
    {
        var cu = _xemTruoc;
        if (cu is null) return;
        _xemTruoc = null;
        _ve = null;
        _khungCuoi = null;
        cu.CoKhungHienThi -= KhiCoKhung;
        cu.CoKhungNhanDien -= KhiCoKhungNhanDien;
        cu.TrangThaiThayDoi -= KhiDoiTrangThai;
        if (_xemTruocRieng) await cu.DisposeAsync();
        Hinh = null;
        TrangThaiXemTruoc = TrangThaiCamera.DaTat;
        ChupCommand.NotifyCanExecuteChanged();
    }

    // Khong sua CameraNguon trong danh sach (Ten, DangBat luu ra settings.json)
    private static CameraNguon BanSao(CameraNguon n) => new()
    {
        Id = n.Id,
        Ten = $"Đăng ký ảnh: {n.Ten}",
        Loai = n.Loai,
        Nguon = n.Nguon,
        DuongDanThietBi = n.DuongDanThietBi,
        Rong = n.Rong,
        Cao = n.Cao,
        LapLai = n.LapLai,
    };

    // Thread camera
    private void KhiCoKhung(object? sender, KhungHinh khung) => _ve?.NhanKhung(khung);

    private void KhiCoKhungNhanDien(object? sender, KhungHinh khung) => _khungCuoi = khung;

    private void KhiDoiTrangThai(object? sender, TrangThaiCamera moi) =>
        _dispatcher.InvokeAsync(() =>
        {
            if (sender != _xemTruoc) return;
            TrangThaiXemTruoc = moi;
            ChupCommand.NotifyCanExecuteChanged();
        });

    partial void OnHinhChanged(WriteableBitmap? value) => ChupCommand.NotifyCanExecuteChanged();
}
