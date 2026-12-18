using System.Globalization;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Man Lich su (LS11-LS24): 3 tab Ra vao, Nhat ky lenh, Canh bao.
// Admin xem cua ca nha; Thanh vien chi thay ra vao va lenh cua minh, canh bao gas va ket noi.
public sealed partial class LichSuViewModel : ViewModelBase
{
    private const string TatCa = "Tất cả";

    private readonly ILichSuService _lichSu;
    private readonly NguoiDungPhien _nguoi;
    private readonly IReadOnlyList<LoaiCanhBao> _loaiThay;
    private IReadOnlyList<DongRaVao> _raVao = [];
    private IReadOnlyList<DongNhatKy> _nhatKy = [];
    private bool _daKhoiTao;
    private IReadOnlyList<CanhBao> _canhBao = [];

    public LichSuViewModel(ILichSuService lichSu, IPhienDangNhap phien, ILogger<LichSuViewModel> logger) : base(logger)
    {
        _lichSu = lichSu;
        _nguoi = phien.HienTai ?? throw new InvalidOperationException("Mở màn Lịch sử khi chưa đăng nhập");
        XemTatCa = PhanQuyen.XemLichSuTatCa(_nguoi.VaiTro);
        _loaiThay = PhanQuyen.LoaiCanhBaoThay(_nguoi.VaiTro);
        DanhSachLoai = [TatCa, .. new[] { LoaiCanhBao.NguoiLa, LoaiCanhBao.DotNhap, LoaiCanhBao.Gas, LoaiCanhBao.Offline }
            .Where(_loaiThay.Contains).Select(NhanLichSu.Loai)];
        _ = KhoiTaoAsync();
    }

    public bool XemTatCa { get; }
    public string PhuDe => XemTatCa
        ? "Ra vào, lệnh và cảnh báo của cả nhà · lưu trong SQLite trên laptop"
        : "Chỉ hiện lịch sử ra vào và lệnh của bạn";

    public IReadOnlyList<string> DanhSachNgay { get; } = ["Hôm nay", "Hôm qua", "7 ngày qua", "30 ngày qua"];
    public ObservableCollection<NguoiLoc> DanhSachNguoi { get; } = [new NguoiLoc(null, TatCa)];
    public IReadOnlyList<string> DanhSachCachMo { get; } =
        [TatCa, "Khuôn mặt", "Vân tay", "Keypad PIN", "App", "Từ xa (Blynk)"];
    public IReadOnlyList<string> DanhSachNguon { get; } = [TatCa, "Khuôn mặt", "Giọng nói", "Nút trên app", "Từ xa (Blynk)"];
    public IReadOnlyList<string> DanhSachThietBi { get; } =
        [TatCa, "Đèn phòng khách", "Đèn phòng ngủ", "Đèn hành lang", "Quạt hút", "Cửa"];
    public IReadOnlyList<string> DanhSachLoai { get; }

    public ObservableCollection<DongRaVaoHien> DongRaVao { get; } = [];
    public ObservableCollection<DongNhatKyHien> DongNhatKy { get; } = [];
    public ObservableCollection<DongCanhBaoHien> DongCanhBao { get; } = [];

    // 0 Ra vao, 1 Nhat ky lenh, 2 Canh bao
    [ObservableProperty] private int _tab;
    // 0 tat ca, 1 thanh cong/da mo, 2 bi chan/tu choi, 3 loi (chi nhat ky)
    [ObservableProperty] private int _trangThai;
    [ObservableProperty] private int _ngay;
    [ObservableProperty] private NguoiLoc? _nguoiChon;
    [ObservableProperty] private string _cachMo = TatCa;
    [ObservableProperty] private string _nguon = TatCa;
    [ObservableProperty] private string _thietBiChon = TatCa;
    [ObservableProperty] private string _loai = TatCa;
    [ObservableProperty] private bool _chiChuaXem;

    [ObservableProperty] private string _nhanTatCa = "";
    [ObservableProperty] private string _nhanChip1 = "";
    [ObservableProperty] private string _nhanChip2 = "";
    [ObservableProperty] private string _nhanChip3 = "";
    [ObservableProperty] private string _nhanChuaXem = "";
    [ObservableProperty] private string _chanTrang = "";
    [ObservableProperty] private string _theLenhHomNay = "";
    [ObservableProperty] private string _theLenhChiTiet = "";
    [ObservableProperty] private string _theApp = "—";
    [ObservableProperty] private string _theMat = "—";
    [ObservableProperty] private string _theGiongNoi = "—";
    [ObservableProperty] private string _theTuXa = "—";
    [ObservableProperty] private string _badgeCanhBao = "";
    [ObservableProperty] private bool _trong;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CoChiTiet))] private DongNhatKyHien? _chiTiet;
    public bool CoChiTiet => ChiTiet != null;
    [RelayCommand] private void MoChiTiet(DongNhatKyHien dong) => ChiTiet = dong;
    [RelayCommand] private void DongChiTiet() => ChiTiet = null;
    [ObservableProperty] private string _loiTrong = "";

    public bool LaRaVao => Tab == 0;
    public bool LaNhatKy => Tab == 1;
    public bool LaCanhBao => Tab == 2;
    public bool KhongCanhBao => Tab != 2;
    public bool CoChipLoi => Tab == 1;
    public bool CoTheThongKe => Tab == 1 && XemTatCa;
    public bool CoLocNguoi => XemTatCa && Tab != 2;

    partial void OnTabChanged(int value)
    {
        TrangThai = 0;
        foreach (var t in new[] { nameof(LaRaVao), nameof(LaNhatKy), nameof(LaCanhBao), nameof(KhongCanhBao), nameof(CoChipLoi), nameof(CoTheThongKe), nameof(CoLocNguoi) })
            OnPropertyChanged(t);
        _ = NapAsync();
    }

    partial void OnNgayChanged(int value) => _ = NapAsync();
    partial void OnNguoiChonChanged(NguoiLoc? value) => _ = NapAsync();
    partial void OnTrangThaiChanged(int value) => Dung();
    partial void OnCachMoChanged(string value) => Dung();
    partial void OnNguonChanged(string value) => Dung();
    partial void OnThietBiChonChanged(string value) => Dung();
    partial void OnLoaiChanged(string value) => Dung();
    partial void OnChiChuaXemChanged(bool value) => Dung();

    [RelayCommand] private void ChonTab(string tab) => Tab = int.Parse(tab, CultureInfo.InvariantCulture);
    [RelayCommand] private void ChonTrangThai(string v) => TrangThai = int.Parse(v, CultureInfo.InvariantCulture);

    [RelayCommand]
    private void BoLoc()
    {
        CachMo = Nguon = ThietBiChon = Loai = TatCa;
        NguoiChon = DanhSachNguoi[0];
        TrangThai = 0;
        ChiChuaXem = false;
    }

    [RelayCommand]
    private Task DanhDauTatCaAsync() => ChayAsync(async () =>
    {
        await _lichSu.DanhDauTatCaDaXemAsync(_loaiThay);
        await NapAsync();
    });

    [RelayCommand]
    private Task DanhDauAsync(int id) => ChayAsync(async () =>
    {
        await _lichSu.DanhDauDaXemAsync(id);
        await NapAsync();
    });

    private async Task KhoiTaoAsync()
    {
        await ChayAsync(async () =>
        {
            if (XemTatCa)
                foreach (var n in await _lichSu.NguoiAsync()) if (n.Id is not null) DanhSachNguoi.Add(n);
            _daKhoiTao = true;
            NguoiChon = DanhSachNguoi[0];
        });
        await NapAsync();
    }

    private BoLocLichSu TaoBoLoc()
    {
        var homNay = DateTime.Today;
        var (tu, den) = Ngay switch
        {
            0 => (homNay, homNay.AddDays(1)),
            1 => (homNay.AddDays(-1), homNay),
            2 => (homNay.AddDays(-6), homNay.AddDays(1)),
            _ => (homNay.AddDays(-29), homNay.AddDays(1)),
        };
        int? id = XemTatCa ? NguoiChon?.Id : _nguoi.Id;
        return new BoLocLichSu(tu, den, id);
    }

    private async Task NapAsync()
    {
        if (!_daKhoiTao) return;
        try
        {
            var loc = TaoBoLoc();
            if (Tab == 0) _raVao = await _lichSu.RaVaoAsync(loc);
            else if (Tab == 1) _nhatKy = await _lichSu.NhatKyAsync(loc);
            _canhBao = await _lichSu.CanhBaoAsync(loc with { NguoiDungId = null }, _loaiThay);
            Loi = null;
            Dung();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Không đọc được lịch sử từ CSDL");
            Loi = "Không đọc được lịch sử, vui lòng thử lại.";
        }
    }
}
