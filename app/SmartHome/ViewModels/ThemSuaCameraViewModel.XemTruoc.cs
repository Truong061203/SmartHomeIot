using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.ViewModels;

// Hop camera: khung xem truoc. Nguon dang chay chinh la nguon nay thi xem chung camera chinh
// (webcam DirectShow chi cho mot ben mo), con lai mo mot CameraService rieng.
public sealed partial class ThemSuaCameraViewModel
{
    private readonly ICameraService _cameraChinh;
    private readonly Func<ICameraService> _taoCamera;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _hoiChip;
    private ICameraService? _xemTruoc;
    private bool _xemTruocRieng;
    private VeKhungHinh? _ve;
    private int _rongKhung;
    private int _caoKhung;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoChuXemTruoc), nameof(HienHinh))]
    private WriteableBitmap? _hinh;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChuXemTruoc), nameof(CoChuXemTruoc), nameof(HienHinh), nameof(MatKetNoi))]
    private TrangThaiCamera _trangThaiXemTruoc;

    [ObservableProperty]
    private string _chipTrai = "";

    [ObservableProperty]
    private string _chipPhai = "";

    [ObservableProperty]
    private bool _coChip;

    public bool CoChuXemTruoc => Hinh is null || TrangThaiXemTruoc != TrangThaiCamera.CoHinh;

    // Mat hinh thi an khung cu, khong de nguoi dung tuong camera van chay
    public bool HienHinh => !CoChuXemTruoc;

    public bool MatKetNoi => TrangThaiXemTruoc == TrangThaiCamera.MatHinh;

    public string ChuXemTruoc => TrangThaiXemTruoc switch
    {
        TrangThaiCamera.DangMo => LaWebcam ? "Đang mở camera…" : "Đang mở file…",
        TrangThaiCamera.MatHinh => LaWebcam ? "Mất kết nối camera · đang thử kết nối lại…" : "Không đọc được file",
        _ => LaWebcam ? "Chọn camera để xem trước" : "Chọn file để xem trước",
    };

    private async Task MoXemTruocAsync()
    {
        await DongXemTruocAsync();
        var nguon = TaoNguon();
        if (nguon is null)
        {
            CapNhatChanDuoi();
            return;
        }

        var dangChay = _danhSach.DanhSach.FirstOrDefault(c => c.DangBat);
        _xemTruocRieng = dangChay is null || !CungNguon(dangChay, nguon);
        _xemTruoc = _xemTruocRieng ? _taoCamera() : _cameraChinh;
        _ve = new VeKhungHinh(_dispatcher, anh => Hinh = anh);
        _xemTruoc.CoKhungHienThi += KhiCoKhung;
        _xemTruoc.TrangThaiThayDoi += KhiDoiTrangThai;
        nguon.Ten = $"Xem trước: {nguon.Ten}";
        if (_xemTruocRieng) _xemTruoc.Bat(nguon);

        TrangThaiXemTruoc = _xemTruoc.TrangThai;
        _hoiChip.Start();
        CapNhatChanDuoi();
    }

    private async Task DongXemTruocAsync()
    {
        var cu = _xemTruoc;
        if (cu is null) return;
        _xemTruoc = null;
        _ve = null;
        cu.CoKhungHienThi -= KhiCoKhung;
        cu.TrangThaiThayDoi -= KhiDoiTrangThai;
        if (_xemTruocRieng) await cu.DisposeAsync();
        Hinh = null;
        TrangThaiXemTruoc = TrangThaiCamera.DaTat;
        CapNhatChip();
    }

    private static bool CungNguon(CameraNguon a, CameraNguon b)
    {
        if (a.Loai != b.Loai) return false;
        if (a.Loai != LoaiNguonCamera.Webcam) return a.Nguon == b.Nguon;
        return (a.DuongDanThietBi ?? a.Nguon) == (b.DuongDanThietBi ?? b.Nguon);
    }

    // Thread camera
    private void KhiCoKhung(object? sender, KhungHinh khung)
    {
        _rongKhung = khung.Rong;
        _caoKhung = khung.Cao;
        _ve?.NhanKhung(khung);
    }

    private void KhiDoiTrangThai(object? sender, TrangThaiCamera moi) =>
        _dispatcher.InvokeAsync(() =>
        {
            if (sender != _xemTruoc) return;
            TrangThaiXemTruoc = moi;
            CapNhatChip();
            CapNhatChanDuoi();
        });

    private void CapNhatChip()
    {
        ChipTrai = LaWebcam ? WebcamChon?.Ten ?? "" : TenFile;
        bool coHinh = _xemTruoc != null && TrangThaiXemTruoc == TrangThaiCamera.CoHinh;
        ChipPhai = !coHinh ? ""
            : LaWebcam ? $"{_rongKhung} × {_caoKhung} · {_xemTruoc!.FpsThucTe:0} fps"
            : LaVideo ? $"{_xemTruoc!.ViTriVideo:mm\\:ss} / {ThongTinFile?.ThoiLuong:mm\\:ss}"
            : $"{_rongKhung} × {_caoKhung}";
        CoChip = coHinh;
    }
}
