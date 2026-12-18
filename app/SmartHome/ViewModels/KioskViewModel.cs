using System.Globalization;
using Microsoft.Extensions.Options;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Man Kiosk toan man hinh: chi xem camera chinh, khong dieu khien gi. Dong Kiosk khong tat camera.
// Khung do "Unknown" khi mat khong khop ai (K13), khung xanh "ten · %" khi khop (K16).
// Loi chao theo trang thai nhan dien: nhan ra (K16), nguoi la bi tu choi (K14). Phan cua o KioskViewModel.Cua.cs.
public sealed partial class KioskViewModel : ViewModelBase, IDisposable
{
    private static readonly string[] TenThu =
        ["Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy"];

    private static readonly TimeSpan KetQuaCuSau = TimeSpan.FromSeconds(1);

    // Vung camera trong luoi thiet ke 1920x1080: 1920 - 2*24 le - 24 khe - 520 cot phai; 1080 - 2*24
    private const double VungRong = 1328;
    private const double VungCao = 1032;
    private const double NhanCachKhung = 38;
    private const int SoDongGanDay = 4;

    private readonly ICameraService _camera;
    private readonly INhanDienService _nhanDien;
    private readonly IRaVaoService _raVao;
    private readonly IDieuPhoiService _dieuPhoi;
    private readonly IMqttService _mqtt;
    private readonly IOptions<CauHinhNhanDien> _nhanDienCauHinh;
    private TimeSpan _choMoLai => TimeSpan.FromSeconds(_nhanDienCauHinh.Value.ChoGiay);
    private DateTime _lucKetQua;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _dongHo;
    private readonly VeKhungHinh _ve;
    private int _rong;
    private int _cao;

    public KioskViewModel(ICameraService camera, INhanDienService nhanDien, IRaVaoService raVao,
        KioskCua cua, ILogger<KioskViewModel> logger) : base(logger)
    {
        _camera = camera;
        _nhanDien = nhanDien;
        _raVao = raVao;
        _dieuPhoi = cua.DieuPhoi;
        _mqtt = cua.Mqtt;
        _nhanDienCauHinh = cua.NhanDien;
        _dispatcher = Application.Current.Dispatcher;
        _ve = new VeKhungHinh(_dispatcher, anh => Hinh = anh);
        _camera.CoKhungHienThi += KhiCoKhung;
        _nhanDien.CoKetQua += KhiCoKetQua;
        _camera.TrangThaiThayDoi += KhiDoiTrangThai;
        TrangThai = _camera.TrangThai;

        _dongHo = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _dongHo.Tick += (_, _) => CapNhatMoiGiay();
        _dongHo.Start();
        CapNhatMoiGiay();
        _raVao.CoSuKienMoi += KhiCoSuKienMoi;
        _dieuPhoi.CoKetQuaMoCua += KhiCoKetQuaMoCua;
        _mqtt.TrangThaiDoi += KhiMqttDoi;
        DocTrangThaiMqtt();
        _ = NapGanDayAsync();
    }

    public event EventHandler? YeuCauDong;

    [ObservableProperty]
    private WriteableBitmap? _hinh;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoHinh), nameof(TieuDe), nameof(PhuDe), nameof(ChuGiua), nameof(LaNguoiLa), nameof(LoaiPhuDe))]
    private TrangThaiCamera _trangThai;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChuGiua))]
    private bool _thayMat;

    // Khung hien tai khop mot thanh vien du nguong
    [ObservableProperty] private bool _khopMat;

    [ObservableProperty] private string _nhanMat = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDe), nameof(PhuDe), nameof(LaNguoiLa), nameof(LoaiPhuDe))]
    private TrangThaiNhanDien _nhanDienHienTai;

    private string _tenNhanRa = "";

    public bool LaNguoiLa => CoHinh && NhanDienHienTai == TrangThaiNhanDien.NguoiLa;

    // Mat cua thanh vien nhung khong chac la ai: khong mo cua, khong goi la nguoi la
    private bool LaKhongChac => CoHinh && NhanDienHienTai is TrangThaiNhanDien.SatNguoiKhac or TrangThaiNhanDien.TrungHoSo;

    // Khung mat theo toa do vung camera (da tinh UniformToFill)
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NhanTren))]
    private Rect _oMat;

    public double NhanTren => Math.Max(0, OMat.Y - NhanCachKhung);

    // O "GẦN ĐÂY": su kien moi nhat tu CSDL
    [ObservableProperty] private IReadOnlyList<SuKienGanDay> _ganDay = [];

    [ObservableProperty] private string _gio = "";
    [ObservableProperty] private string _ngay = "";
    [ObservableProperty] private string _chipCamera = "";

    public bool CoHinh => TrangThai == TrangThaiCamera.CoHinh;

    public string TieuDe => TrangThai switch
    {
        TrangThaiCamera.CoHinh when !_nhanDien.SanSang => "Thiếu model nhận diện",
        TrangThaiCamera.CoHinh when TieuDeCua is { } tieuDeCua => tieuDeCua,
        TrangThaiCamera.CoHinh when NhanDienHienTai == TrangThaiNhanDien.NhanRa => $"Xin chào, {_tenNhanRa}",
        TrangThaiCamera.CoHinh when NhanDienHienTai == TrangThaiNhanDien.NguoiLa => "Không nhận ra bạn",
        TrangThaiCamera.CoHinh when LaKhongChac => "Chưa xác định được bạn",
        TrangThaiCamera.CoHinh => "Sẵn sàng nhận diện",
        TrangThaiCamera.DangMo => "Đang mở camera…",
        _ => "Không tìm thấy camera",
    };

    public string PhuDe => TrangThai switch
    {
        TrangThaiCamera.CoHinh when !_nhanDien.SanSang => "Mở cửa bằng vân tay hoặc PIN",
        TrangThaiCamera.CoHinh when PhuDeCua is { } phuDeCua => phuDeCua,
        TrangThaiCamera.CoHinh when NhanDienHienTai == TrangThaiNhanDien.NguoiLa => "Hãy dùng vân tay hoặc PIN tại cửa",
        TrangThaiCamera.CoHinh when NhanDienHienTai == TrangThaiNhanDien.TrungHoSo => "Khuôn mặt thuộc 2 tài khoản, liên hệ Admin",
        TrangThaiCamera.CoHinh when NhanDienHienTai == TrangThaiNhanDien.SatNguoiKhac => "Hãy dùng vân tay hoặc PIN tại cửa",
        TrangThaiCamera.CoHinh => "Đứng trước camera để mở cửa",
        TrangThaiCamera.DangMo => "Vui lòng chờ",
        _ => "Đang thử kết nối lại… Mở cửa bằng vân tay hoặc PIN",
    };

    public string ChuGiua => TrangThai switch
    {
        TrangThaiCamera.CoHinh => ThayMat || !_nhanDien.SanSang ? "" : "Chưa thấy ai trong khung hình",
        TrangThaiCamera.DangMo => "Đang mở camera…",
        _ => "Không tìm thấy camera",
    };

    [RelayCommand]
    private void Dong() => YeuCauDong?.Invoke(this, EventArgs.Empty);

    private void KhiCoKhung(object? sender, KhungHinh khung)
    {
        _rong = khung.Rong;
        _cao = khung.Cao;
        _ve.NhanKhung(khung);
    }

    // Thread nhan dien (~5 lan/giay): doi toa do roi cap nhat tren thread giao dien
    private void KhiCoKetQua(object? sender, KetQuaNhanDien ketQua) =>
        _dispatcher.InvokeAsync(() =>
        {
            _lucKetQua = DateTime.UtcNow;
            if (ketQua.MatChinh is { } mat) OMat = DoiToaDo(mat, ketQua.RongKhung, ketQua.CaoKhung);
            ThayMat = ketQua.MatChinh != null;
            CapNhatNhan(ketQua);
        });

    // Ho ten; thanh vien chua dien ho ten thi dung ten dang nhap
    private static string TenHienThi(KetQuaSoKhop soKhop) =>
        string.IsNullOrWhiteSpace(soKhop.HoTen) ? soKhop.TenDangNhap ?? "" : soKhop.HoTen;

    // Nhan tren khung mat va loi chao (K16), hien ho ten
    private void CapNhatNhan(KetQuaNhanDien ketQua)
    {
        var soKhop = ketQua.SoKhop;
        KhopMat = soKhop is { Khop: true };
        NhanMat = soKhop is { Khop: true } khop
            ? string.Create(CultureInfo.InvariantCulture, $"{TenHienThi(khop)} · {khop.DoGiong * 100:0}%")
            : "Unknown";
        if (ketQua.TrangThai == TrangThaiNhanDien.NhanRa) _tenNhanRa = TenHienThi(soKhop!);
        // Mot khung dang xet chen giua (mat mo, quay dau) khong xoa loi chao vua hien
        bool giuLoiChao = ketQua.TrangThai == TrangThaiNhanDien.DangXet
            && NhanDienHienTai != TrangThaiNhanDien.KhongCoMat;
        if (!giuLoiChao) NhanDienHienTai = ketQua.TrangThai;
    }

    // Anh hien UniformToFill, can giua: phong to roi cat deu hai ben
    private static Rect DoiToaDo(MatPhatHien mat, int rong, int cao)
    {
        double tiLe = Math.Max(VungRong / rong, VungCao / cao);
        double lechX = (VungRong - rong * tiLe) / 2;
        double lechY = (VungCao - cao * tiLe) / 2;
        return new Rect(mat.X * tiLe + lechX, mat.Y * tiLe + lechY, mat.Rong * tiLe, mat.Cao * tiLe);
    }

    private void KhiCoSuKienMoi(object? sender, EventArgs e) => _dispatcher.InvokeAsync(NapGanDayAsync);

    // Kiosk khong co nut bam; loi CSDL chi ghi log, giu danh sach cu
    private async Task NapGanDayAsync()
    {
        try
        {
            GanDay = await _raVao.GanDayAsync(SoDongGanDay);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Đọc sự kiện gần đây thất bại, giữ danh sách cũ");
        }
    }

    private void KhiDoiTrangThai(object? sender, TrangThaiCamera trangThai) =>
        _dispatcher.InvokeAsync(() => TrangThai = trangThai);

    private void CapNhatMoiGiay()
    {
        if (ThayMat && (!CoHinh || DateTime.UtcNow - _lucKetQua > KetQuaCuSau))
        {
            ThayMat = false;
            NhanDienHienTai = TrangThaiNhanDien.KhongCoMat;
        }
        CapNhatLoiBaoCua();
        var bayGio = DateTime.Now;
        Gio = bayGio.ToString("HH:mm", CultureInfo.InvariantCulture);
        Ngay = $"{TenThu[(int)bayGio.DayOfWeek]}, {bayGio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}";
        ChipCamera = CoHinh
            ? string.Create(CultureInfo.InvariantCulture, $"Camera đang chạy · {_rong}×{_cao} · {_camera.FpsThucTe:0} fps")
            : "Camera chưa có hình";
    }

    public void Dispose()
    {
        _dongHo.Stop();
        _camera.CoKhungHienThi -= KhiCoKhung;
        _camera.TrangThaiThayDoi -= KhiDoiTrangThai;
        _nhanDien.CoKetQua -= KhiCoKetQua;
        _raVao.CoSuKienMoi -= KhiCoSuKienMoi;
        _dieuPhoi.CoKetQuaMoCua -= KhiCoKetQuaMoCua;
        _mqtt.TrangThaiDoi -= KhiMqttDoi;
    }
}
