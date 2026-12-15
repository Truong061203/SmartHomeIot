using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartHome.Services.Vision;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Sau khi luu: Id de chon lai dong, SoAnh de viet toast
public sealed record KetQuaDangKyAnh(int Id, int SoAnh);

// Mot o anh nho duoi khung camera (Nhin thang / Quay trai / Quay phai)
public sealed partial class OAnhMat(string nhan) : ObservableObject
{
    public string Nhan { get; } = nhan;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoAnh))]
    private BitmapSource? _anh;

    public bool CoAnh => Anh != null;
}

// Hop dang ky anh khuon mat (thiet ke TV31-TV35): chup 1 anh tu camera hoac chon tu may, roi luu.
// Khung xem truoc o .XemTruoc.cs.
public sealed partial class DangKyAnhViewModel : ViewModelBase
{

    private readonly ThanhVien _thanhVien;
    private readonly IOptions<CauHinhNhanDien> _nhanDien;
    private readonly IKhuonMatService _khuonMat;
    private readonly IDialogService _dialog;
    private readonly List<AnhMatDangKy> _cacAnh = [];

    public DangKyAnhViewModel(ThanhVien thanhVien, IKhuonMatService khuonMat, IDialogService dialog,
        NguonXemTruoc nguonXemTruoc, IOptions<CauHinhNhanDien> nhanDien, ILogger<DangKyAnhViewModel> logger)
        : base(logger)
    {
        _thanhVien = thanhVien;
        _khuonMat = khuonMat;
        _nhanDien = nhanDien;
        _dialog = dialog;
        _danhSach = nguonXemTruoc.DanhSach;
        _cameraChinh = nguonXemTruoc.CameraChinh;
        _taoCamera = nguonXemTruoc.TaoCamera;
        _doWebcam = nguonXemTruoc.DoWebcam;
        _dispatcher = Dispatcher.CurrentDispatcher;
        CacO = [new OAnhMat("Ảnh khuôn mặt")];
        _ = ChayAsync(KhoiTaoCameraAsync);
    }

    public event EventHandler<KetQuaDangKyAnh?>? Dong;

    public string TieuDe => $"Đăng ký ảnh · {_thanhVien.HoTen}";
    public IReadOnlyList<OAnhMat> CacO { get; }
    public int SoAnh => _cacAnh.Count;
    public bool DuAnh => SoAnh >= 1;
    public string ChipBuoc => DuAnh ? "Đã có ảnh" : "Chụp 1 ảnh";
    public string GoiY => DuAnh ? "Bấm Lưu, hoặc chụp lại để thay ảnh" : "Nhìn thẳng vào camera rồi bấm Chụp";

    // Bang xanh "Anh dat" sau moi lan chup dat; null thi an
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoThongBaoDat))]
    private string? _thongBaoDat;

    public bool CoThongBaoDat => ThongBaoDat != null;

    private bool CoTheChup() => HienHinh;
    private bool CoTheLuu() => SoAnh > 0;

    [RelayCommand(CanExecute = nameof(CoTheChup))]
    private Task Chup() => ChayAsync(async () =>
    {
        var khung = _khungCuoi;
        if (khung is null)
        {
            Loi = "Chưa có hình từ camera, thử lại sau giây lát.";
            return;
        }
        await XetVaThemAsync(khung);
    }, "Không chụp được ảnh.");

    [RelayCommand]
    private Task ChonFile() => ChayAsync(async () =>
    {
        string? duongDan = _dialog.ChonFile("Chọn ảnh khuôn mặt", "Ảnh|*.jpg;*.jpeg;*.png;*.bmp");
        if (duongDan is null) return;
        var khung = await Task.Run(() => _khuonMat.DocFile(duongDan));
        if (khung is null)
        {
            Loi = "Không đọc được file ảnh này. Chọn ảnh JPG hoặc PNG khác.";
            return;
        }
        await XetVaThemAsync(khung);
    }, "Không đọc được ảnh đã chọn.");

    [RelayCommand(CanExecute = nameof(CoTheLuu))]
    private Task Luu() => ChayAsync(async () =>
    {
        await _khuonMat.LuuAsync(_thanhVien.Id, _thanhVien.TenDangNhap, _cacAnh);
        await DongXemTruocAsync();
        Dong?.Invoke(this, new KetQuaDangKyAnh(_thanhVien.Id, SoAnh));
    }, "Không lưu được ảnh. Kiểm tra thư mục dữ liệu rồi thử lại.");

    [RelayCommand]
    private async Task Huy()
    {
        await DongXemTruocAsync();
        Dong?.Invoke(this, null);
    }

    private async Task XetVaThemAsync(KhungHinh khung)
    {
        ThongBaoDat = null;
        var ketQua = await Task.Run(() => _khuonMat.KiemTra(khung));
        if (ketQua.Anh is null)
        {
            Loi = LyDo(ketQua.KetQua);
            return;
        }
        if (SoKhop.TimTrung(ketQua.Anh.Embedding, _khuonMat.CacMau, _thanhVien.Id, _nhanDien.Value.NguongTrungAnh) is { } trung)
        {
            Loi = $"Khuôn mặt này giống {trung.HoTen} đã đăng ký. Không dùng một mặt cho hai tài khoản.";
            return;
        }
        CacO[0].Anh = TaoAnhNho(ketQua.Anh);
        _cacAnh.Clear();
        _cacAnh.Add(ketQua.Anh);
        ThongBaoDat = "Ảnh đạt · bấm Lưu để hoàn tất";
        OnPropertyChanged(nameof(SoAnh));
        OnPropertyChanged(nameof(ChipBuoc));
        OnPropertyChanged(nameof(GoiY));
        CapNhatNut();
    }

    private void CapNhatNut()
    {
        ChupCommand.NotifyCanExecuteChanged();
        ChonFileCommand.NotifyCanExecuteChanged();
        LuuCommand.NotifyCanExecuteChanged();
    }

    private static string LyDo(KiemTraAnhMat ketQua) => ketQua switch
    {
        KiemTraAnhMat.KhongThayMat => "Không thấy khuôn mặt. Nhìn vào camera, đủ sáng rồi chụp lại.",
        KiemTraAnhMat.NhieuMat => "Có nhiều người trong ảnh. Chỉ để một người trong khung rồi chụp lại.",
        KiemTraAnhMat.MatQuaNho => "Mặt quá nhỏ. Lại gần camera hơn rồi chụp lại.",
        _ => "Chưa nạp được model nhận diện nên chưa đăng ký ảnh được.",
    };

    // Cat vuong quanh mat (rong hon mat mot chut) de o anh nho thay ro mat
    private static CroppedBitmap TaoAnhNho(AnhMatDangKy anh)
    {
        var k = anh.Khung;
        var m = anh.Mat;
        int canh = (int)Math.Min(Math.Max(m.Rong, m.Cao) * 1.6f, Math.Min(k.Rong, k.Cao));
        int x = Math.Clamp((int)(m.X + m.Rong / 2 - canh / 2f), 0, k.Rong - canh);
        int y = Math.Clamp((int)(m.Y + m.Cao / 2 - canh / 2f), 0, k.Cao - canh);
        var toanBo = BitmapSource.Create(k.Rong, k.Cao, 96, 96, PixelFormats.Bgr24, null, k.Bgr, k.Rong * 3);
        var cat = new CroppedBitmap(toanBo, new System.Windows.Int32Rect(x, y, canh, canh));
        cat.Freeze();
        return cat;
    }
}
