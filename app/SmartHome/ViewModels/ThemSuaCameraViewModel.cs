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

public sealed record ThamSoHopCamera(CameraNguon? DangSua);

// Noi dung toast sau khi luu
public sealed record KetQuaHopCamera(string TieuDe, string Phu);

// Hop Them / Sua camera (thiet ke man 2.1, 2.2, 3.2). Do webcam va chon file o .Nguon.cs, xem truoc o .XemTruoc.cs.
public sealed partial class ThemSuaCameraViewModel : ViewModelBase
{
    private readonly IDanhSachCameraService _danhSach;
    private readonly INguonCameraService _nguon;
    private readonly IDialogService _hopThoai;
    private readonly CameraNguon? _dangSua;
    private readonly DoPhanGiai _macDinh;
    private string _tenTuDong = "";

    public ThemSuaCameraViewModel(ThamSoHopCamera thamSo, IDanhSachCameraService danhSach, INguonCameraService nguon,
        IDialogService hopThoai, ICameraService cameraChinh, Func<ICameraService> taoCamera,
        IOptions<CauHinhNhanDien> nhanDien, IOptions<CauHinhCamera> camera, ILogger<ThemSuaCameraViewModel> logger)
        : base(logger)
    {
        _danhSach = danhSach;
        _nguon = nguon;
        _hopThoai = hopThoai;
        _cameraChinh = cameraChinh;
        _taoCamera = taoCamera;
        _dangSua = thamSo.DangSua;
        _macDinh = new DoPhanGiai(camera.Value.Rong, camera.Value.Cao);
        _dispatcher = Application.Current.Dispatcher;
        _hoiChip = new DispatcherTimer(TimeSpan.FromMilliseconds(500), DispatcherPriority.Background, (_, _) => CapNhatChip(), _dispatcher);

        var nd = nhanDien.Value;
        string nguong = nd.Nguong.ToString("0.00", CultureInfo.InvariantCulture);
        QuyTac = $"Ngưỡng {nguong} · {nd.SoKhungLienTiep} khung liên tiếp · chờ {nd.ChoGiay} giây · bỏ mặt nhỏ hơn {nd.MatNhoNhatPx} px";

        if (_dangSua != null)
        {
            _loai = _dangSua.Loai;
            _ten = _dangSua.Ten;
            _lapLai = _dangSua.LapLai;
        }
        ChayNen(KhoiTaoAsync);
    }

    public event EventHandler<KetQuaHopCamera?>? Dong;

    public bool LaSua => _dangSua != null;
    public bool DoiLoaiDuoc => !LaSua;
    public string TieuDe => LaSua ? "Sửa camera" : "Thêm camera";
    public string QuyTac { get; }

    public string PhuDe => _dangSua != null
        ? $"{_dangSua.Ten} · thêm ngày {_dangSua.ThemLuc:dd/MM/yyyy} · 0 lượt hôm nay"
        : LaNguonTest ? "Nguồn test để thử nhận diện khi chưa có người đứng trước camera" : "";

    public bool CoPhuDe => PhuDe.Length > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LaWebcam), nameof(LaVideo), nameof(LaAnh), nameof(LaNguonTest), nameof(PhuDe),
        nameof(CoPhuDe), nameof(NhanTen), nameof(GoiYTen), nameof(NutLuu), nameof(HienQuyTac), nameof(TieuDeFile),
        nameof(HienDanhSachWebcam), nameof(HienDongSuaWebcam))]
    private LoaiNguonCamera _loai;

    // Them: danh sach webcam + o do phan giai ben phai; Sua: mot dong ten webcam kem o do phan giai (man 3.2)
    public bool HienDanhSachWebcam => LaWebcam && !LaSua;
    public bool HienDongSuaWebcam => LaWebcam && LaSua;
    public bool LaWebcam => Loai == LoaiNguonCamera.Webcam;
    public bool LaVideo => Loai == LoaiNguonCamera.Video;
    public bool LaAnh => Loai == LoaiNguonCamera.Anh;
    public bool LaNguonTest => !LaWebcam;
    public string NhanTen => LaNguonTest ? "Tên nguồn" : "Tên camera";
    public string GoiYTen => LaNguonTest ? "Hiển thị kèm nhãn TEST" : "Ví dụ: Cửa chính, Phòng khách";
    public string NutLuu => LaSua ? "Lưu thay đổi" : LaNguonTest ? "Thêm nguồn test" : "Thêm camera";
    public bool HienQuyTac => LaSua || LaNguonTest;

    [ObservableProperty]
    private string _ten = "";

    [ObservableProperty]
    private string _trangThaiChanDuoi = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LuuCommand))]
    private bool _coTheLuu;

    [RelayCommand]
    private void ChonLoai(LoaiNguonCamera loai) => Loai = loai;

    partial void OnLoaiChanged(LoaiNguonCamera value) => ChayNen(DoiLoaiAsync);

    partial void OnTenChanged(string value) => CapNhatChanDuoi();

    [RelayCommand]
    private Task HuyAsync() => DongHopAsync(null);

    [RelayCommand(CanExecute = nameof(CoTheLuu))]
    private Task LuuAsync() => ChayAsync(LuuThatAsync, "Lưu camera thất bại, thử lại.");

    private async Task KhoiTaoAsync()
    {
        if (LaWebcam) await TimWebcamAsync();
        else if (_dangSua != null) await NapFileAsync(_dangSua.Nguon);
        else CapNhatChanDuoi();
    }

    private async Task DoiLoaiAsync()
    {
        await DongXemTruocAsync();
        DuongDanFile = null;
        ThongTinFile = null;
        if (Ten == _tenTuDong)
        {
            _tenTuDong = "";
            Ten = "";
        }
        if (LaWebcam && DanhSachWebcam.Count == 0) await TimWebcamAsync();
        else if (LaWebcam) await MoXemTruocAsync();
        CapNhatChanDuoi();
    }

    private async Task LuuThatAsync()
    {
        var moi = TaoNguon()!;
        moi.Ten = Ten.Trim();
        // Nha webcam cua xem truoc truoc khi camera chinh mo lai
        await DongXemTruocAsync();
        if (_dangSua != null)
        {
            await _danhSach.SuaAsync(_dangSua, moi);
            await DongHopAsync(new KetQuaHopCamera($"Đã lưu thay đổi {moi.Ten}.", ""));
            return;
        }
        _danhSach.Them(moi);
        string loai = moi.Loai == LoaiNguonCamera.Webcam ? "camera" : "nguồn";
        await DongHopAsync(new KetQuaHopCamera($"Đã lưu {loai} {moi.Ten}.", "Nguồn đang tắt. Bật dòng đó để chạy thử."));
    }

    private async Task DongHopAsync(KetQuaHopCamera? ketQua)
    {
        _hoiChip.Stop();
        await DongXemTruocAsync();
        Dong?.Invoke(this, ketQua);
    }

    // Camera tu cau hinh dang chon tren hop; null khi chua chon webcam / file
    private CameraNguon? TaoNguon()
    {
        if (LaWebcam)
        {
            if (WebcamChon is null) return null;
            return new CameraNguon
            {
                Ten = Ten,
                Loai = LoaiNguonCamera.Webcam,
                Nguon = WebcamChon.ChiSo.ToString(CultureInfo.InvariantCulture),
                DuongDanThietBi = WebcamChon.DuongDan,
                Rong = MucChon?.Muc?.Rong,
                Cao = MucChon?.Muc?.Cao,
            };
        }
        if (DuongDanFile is null) return null;
        return new CameraNguon { Ten = Ten, Loai = Loai, Nguon = DuongDanFile, LapLai = LapLai };
    }

    private void CapNhatChanDuoi()
    {
        string? loi = KiemTra();
        string sanSang = LaSua ? "Sẵn sàng lưu thay đổi."
            : LaWebcam ? "Đã kết nối được camera · có thể thêm camera" : "Đã đọc được file · có thể thêm";
        TrangThaiChanDuoi = loi ?? sanSang;
        CoTheLuu = loi is null;
    }

    private string? KiemTra()
    {
        string? loiNguon = LaWebcam ? KiemTraWebcam() : KiemTraFile();
        if (loiNguon != null) return loiNguon;
        if (string.IsNullOrWhiteSpace(Ten)) return LaNguonTest ? "Nhập tên nguồn" : "Nhập tên camera";
        return null;
    }

    private string? KiemTraWebcam()
    {
        if (DangTim) return "Đang tìm camera trên máy…";
        if (WebcamChon is null) return DanhSachWebcam.Count == 0 ? "Không tìm thấy camera" : "Chọn một camera";
        if (DaCoTrongDanhSach(WebcamChon)) return "Camera này đã có trong danh sách";
        return TrangThaiXemTruoc switch
        {
            TrangThaiCamera.CoHinh => null,
            TrangThaiCamera.MatHinh => "Không kết nối được camera, kiểm tra dây cắm · app đang tự kết nối lại",
            _ => "Đang mở camera…",
        };
    }

    private string? KiemTraFile()
    {
        if (DuongDanFile is null) return LaVideo ? "Chọn file video" : "Chọn file ảnh";
        return ThongTinFile is null ? "Không đọc được file, chọn file khác" : null;
    }

    private void ChayNen(Func<Task> viec) => _ = ChayNenAsync(viec);

    private async Task ChayNenAsync(Func<Task> viec)
    {
        try
        {
            await viec();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Hộp camera: thao tác lỗi");
            Loi = "Có lỗi, chi tiết đã ghi vào file log.";
        }
    }
}
