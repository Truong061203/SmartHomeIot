using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Gom phu thuoc chung de constructor khong qua 4 tham so
public sealed record ThamSoCameraViewModel(IDialogService Dialog, INhanDienService NhanDien, ILogger<CameraViewModel> Logger);

public enum BoLocCamera
{
    TatCa,
    DangChay,
    MatTinHieu,
    DaTat,
}

// Man Camera: danh sach camera, o loc, banner trang thai, thanh duoi day.
// Xoa/hoan tac o CameraViewModel.Xoa.cs, hop Them/Sua o CameraViewModel.Hop.cs.
public sealed partial class CameraViewModel : ViewModelBase, IDisposable
{
    private readonly IDanhSachCameraService _danhSach;
    private readonly Dispatcher _dispatcher;
    private readonly double _nguong;
    private readonly Func<ThamSoHopCamera, ThemSuaCameraViewModel> _taoHop;
    private readonly IDialogService _dialog;
    private readonly INhanDienService _nhanDien;
    private readonly DispatcherTimer _dongHoXuLy;
    private List<CameraDongViewModel> _tatCa = [];

    public CameraViewModel(IDanhSachCameraService danhSach, Func<ThamSoHopCamera, ThemSuaCameraViewModel> taoHop,
        IOptions<CauHinhNhanDien> nhanDien, ThamSoCameraViewModel thamSo)
        : base(thamSo.Logger)
    {
        _nhanDien = thamSo.NhanDien;
        _danhSach = danhSach;
        _taoHop = taoHop;
        _dialog = thamSo.Dialog;
        _nguong = nhanDien.Value.Nguong;
        _dispatcher = Application.Current.Dispatcher;
        _danhSach.ThayDoi += KhiDanhSachDoi;
        LamMoi();

        _dongHoXuLy = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _dongHoXuLy.Tick += (_, _) => CapNhatXuLy();
        _dongHoXuLy.Start();
    }

    [ObservableProperty]
    private IReadOnlyList<CameraDongViewModel> _dongHienThi = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocTatCa), nameof(LocDangChay), nameof(LocMatTinHieu), nameof(LocDaTat))]
    private BoLocCamera _boLoc;

    [ObservableProperty] private string _tomTat = "";
    [ObservableProperty] private string _nhanTatCa = "";
    [ObservableProperty] private string _nhanDangChay = "";
    [ObservableProperty] private string _nhanMatTinHieu = "";
    [ObservableProperty] private string _nhanDaTat = "";
    [ObservableProperty] private string _thanhDuoiTrai = "";
    [ObservableProperty] private string _thanhDuoiPhai = "";
    [ObservableProperty] private string _dongTrong = "";
    [ObservableProperty] private string _canhBaoMatTinHieu = "";
    [ObservableProperty] private bool _coMatTinHieu;
    [ObservableProperty] private bool _danhSachTrong;
    [ObservableProperty] private bool _khongCameraNaoChay;
    [ObservableProperty] private bool _bangTrong;

    public bool LocTatCa => BoLoc == BoLocCamera.TatCa;
    public bool LocDangChay => BoLoc == BoLocCamera.DangChay;
    public bool LocMatTinHieu => BoLoc == BoLocCamera.MatTinHieu;
    public bool LocDaTat => BoLoc == BoLocCamera.DaTat;

    [RelayCommand]
    private void ChonLoc(BoLocCamera loc) => BoLoc = loc;

    partial void OnBoLocChanged(BoLocCamera value) => LocLai();

    public Task BatAsync(CameraDongViewModel dong) =>
        ChayAsync(() => _danhSach.BatAsync(dong.Camera), "Không bật được camera.");

    public Task TatAsync(CameraDongViewModel dong) =>
        ChayAsync(() => _danhSach.TatAsync(dong.Camera), "Không tắt được camera.");

    public void MoKiosk() => _dialog.MoKiosk();

    private void KhiDanhSachDoi(object? sender, EventArgs e) => _dispatcher.InvokeAsync(LamMoi);

    private void LamMoi()
    {
        _tatCa = _danhSach.DanhSach
            .Select((camera, i) => new CameraDongViewModel(camera, i + 1, _danhSach.TrangThaiCua(camera), this))
            .ToList();
        CapNhatSoLieu();
        CapNhatXuLy();
        LocLai();
    }

    // Cot XU LY: so khung/giay model xu ly duoc tren camera dang co hinh
    private void CapNhatXuLy()
    {
        string xuLy = _nhanDien.SanSang
            ? string.Create(CultureInfo.InvariantCulture, $"{_nhanDien.FpsXuLy:0} fps")
            : "Thiếu model";
        foreach (var dong in _tatCa) dong.XuLy = dong.TrangThai == TrangThaiCamera.CoHinh ? xuLy : "—";
    }

    private void CapNhatSoLieu()
    {
        int tong = _tatCa.Count;
        int dangChay = _tatCa.Count(d => d.TrangThai is TrangThaiCamera.CoHinh or TrangThaiCamera.DangMo);
        var matHinh = _tatCa.FirstOrDefault(d => d.TrangThai == TrangThaiCamera.MatHinh);
        int soMat = matHinh is null ? 0 : 1;
        int daTat = _tatCa.Count(d => d.TrangThai == TrangThaiCamera.DaTat);
        int soTest = _tatCa.Count(d => d.LaNguonTest);

        string phu = soMat > 0 ? $" · {soMat} mất tín hiệu" : soTest > 0 ? $" · {soTest} nguồn test" : "";
        TomTat = $"{tong} camera · {dangChay} đang chạy{phu}";
        NhanTatCa = $"Tất cả · {tong}";
        NhanDangChay = $"Đang chạy · {dangChay}";
        NhanMatTinHieu = $"Mất tín hiệu · {soMat}";
        NhanDaTat = $"Đã tắt · {daTat}";

        DanhSachTrong = tong == 0;
        CoMatTinHieu = matHinh != null;
        CanhBaoMatTinHieu = matHinh is null ? ""
            : $"{matHinh.Ten} mất tín hiệu. Nhận diện tạm dừng, không tự mở cửa cho tới khi có hình lại.";
        KhongCameraNaoChay = tong > 0 && dangChay == 0 && !CoMatTinHieu;

        string nguong = _nguong.ToString("0.00", CultureInfo.InvariantCulture);
        ThanhDuoiTrai = $"Dùng tại máy · Camera: {dangChay} / {tong} đang chạy · Chỉ 1 nguồn chạy một lúc";
        ThanhDuoiPhai = $"Nhận diện nền: {(dangChay > 0 ? "đang chạy" : "đã dừng")} · Ngưỡng {nguong}";
    }

    private void LocLai()
    {
        DongHienThi = BoLoc switch
        {
            BoLocCamera.DangChay => _tatCa.Where(d => d.TrangThai is TrangThaiCamera.CoHinh or TrangThaiCamera.DangMo).ToList(),
            BoLocCamera.MatTinHieu => _tatCa.Where(d => d.TrangThai == TrangThaiCamera.MatHinh).ToList(),
            BoLocCamera.DaTat => _tatCa.Where(d => d.TrangThai == TrangThaiCamera.DaTat).ToList(),
            _ => _tatCa,
        };
        BangTrong = DongHienThi.Count == 0;
        DongTrong = DanhSachTrong ? "Chưa có camera nào. Bấm “Thêm camera” để thêm." : "Không có camera nào ở mục này.";
    }

    public void Dispose()
    {
        _danhSach.ThayDoi -= KhiDanhSachDoi;
        _dongHoXuLy.Stop();
        // Roi man khi hop dang mo: dong hop de nha webcam cua khung xem truoc
        HopCamera?.HuyCommand.Execute(null);
        _huyToast?.Cancel();
        _huyToast?.Dispose();
    }
}
