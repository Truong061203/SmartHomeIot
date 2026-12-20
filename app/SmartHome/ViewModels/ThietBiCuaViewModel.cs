using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;
using SmartHome.ViewModels.Base;

namespace SmartHome.ViewModels;

// Gom dich vu de constructor khong qua 4 tham so
public sealed record ThietBiCuaDichVu(
    IMqttService Mqtt, IDieuPhoiService DieuPhoi, ITaiKhoanService TaiKhoan, IChongDoanMatKhau ChongDoan);

// Man Thiet bi & Cua (TB11, hop mat khau TQ22). Hien the Cua chinh: trang thai, nut Mo cua, 5 lan mo gan nhat.
// Khach khong thay the Cua. Mo cua tu app phai nhap lai mat khau tai khoan cua nguoi bam.
public sealed partial class ThietBiCuaViewModel : ViewModelBase, IDisposable
{
    private readonly ThietBiCuaDichVu _dv;
    private readonly INhatKyLenhService _nhatKy;
    private readonly NguoiDungPhien _nguoi;
    private readonly ILogger<ThietBiCuaViewModel> _logger;

    public ThietBiCuaViewModel(
        ThietBiCuaDichVu dv, INhatKyLenhService nhatKy, IPhienDangNhap phien, ILogger<ThietBiCuaViewModel> logger)
        : base(logger)
    {
        _dv = dv;
        _nhatKy = nhatKy;
        _logger = logger;
        _nguoi = phien.HienTai ?? throw new InvalidOperationException("Mở màn Thiết bị khi chưa đăng nhập");
        CoTheCua = PhanQuyen.DuocMoCuaTuApp(_nguoi.VaiTro);
        _dv.Mqtt.TrangThaiDoi += KhiTrangThaiDoi;
        CapNhatTrangThai();
        _ = TaiAsync();
    }

    public ObservableCollection<LanMoCuaDong> MoGanDay { get; } = [];

    public ObservableCollection<ThietBiDong> ThietBiDong { get; } =
    [
        new(ThietBi.DenPhongKhach, "Đèn phòng khách", ""),
        new(ThietBi.DenHanhLang, "Đèn hành lang", "Tự bật 10 giây khi PIR thấy người"),
        new(ThietBi.DenPhongNgu, "Đèn phòng ngủ", ""),
        new(ThietBi.Quat, "Quạt hút", "tự bật và khóa công tắc khi gas Cảnh báo"),
    ];

    // Tat cong tac khi mat broker hoac ESP32 offline (khong gui duoc)
    [ObservableProperty] private bool _dieuKhienDuoc;

    // Khach: khong co the Cua
    public bool CoTheCua { get; }
    public string TenNguoiDung => _nguoi.TenDangNhap;

    [ObservableProperty] private bool _esp32Online;
    [ObservableProperty] private bool _mqttKetNoi;
    [ObservableProperty] private bool _duocMoCua;
    [ObservableProperty] private string _chuTrangThaiCua = "Chưa rõ";

    // Dai chip tren cung va banner vang khi mat ESP32 (TB32)
    public DaiNoiEsp32 Dai { get; } = new();
    public string Esp32Chu => _dv.Mqtt.QuaUsb ? "USB" : Dai.ChuChip;
    public string MqttChu => MqttKetNoi ? "Đang chạy" : "Mất kết nối";
    public bool MatEsp32 => !Esp32Online;
    public string ChuMatEsp32 => DaiNoiEsp32.ChuMat(_lucThay, _dv.DieuPhoi.CheDoMock
        ? "Chế độ mock: lệnh đèn, quạt vẫn gửi lên broker, công tắc hiện theo lệnh vừa gửi; cửa vẫn khóa."
        : "Lệnh từ app tạm khóa; nút chạm, vân tay, keypad vẫn dùng tại chỗ.");
    public string ChuKhoaThietBi => _dv.DieuPhoi.CheDoMock ? "Chế độ mock: lệnh vẫn gửi" : "Không gửi được lệnh khi mất ESP32";
    // Lan cuoi thay ESP32 online hoac gui so lieu; null khi chua tung nhan
    private DateTime? _lucThay;
    private bool _lanDauCapNhat = true;

    // Theo vai tro (TB12/TB13): chi Admin thay dai chip; phu de moi vai tro mot cau
    public bool LaAdmin => _nguoi.VaiTro == VaiTro.Admin;
    public string PhuDe => _nguoi.VaiTro switch
    {
        VaiTro.Admin => "Bật tắt đèn, quạt và mở cửa · lệnh đi qua bộ điều phối và MQTT",
        VaiTro.ThanhVien => "Bật tắt đèn, quạt và mở cửa",
        _ => "Tài khoản khách chỉ bật tắt đèn và quạt",
    };

    // Banner do khi gas Canh bao (TB31)
    public bool GasCanhBao => _dv.Mqtt.QuatBiKhoaGas;

    // The Cua theo trang thai: dong / dang mo (TB22) / mat ESP32 (TB32)
    [ObservableProperty] private string _dongCua1 = "";
    [ObservableProperty] private string _dongCua2 = "";
    [ObservableProperty] private string _chuNutCua = "Mở cửa";
    [ObservableProperty] private bool _nutCuaBam;

    [ObservableProperty] private bool _coHoiMoCua;
    [ObservableProperty] private string _matKhau = "";
    [ObservableProperty] private bool _hienMatKhau;
    [ObservableProperty] private string? _loiMatKhau;
    [ObservableProperty] private string? _thongBao;

    public string GhiChuNut => DuocMoCua ? "" : "Bạn chưa được cấp quyền mở cửa";

    partial void OnDuocMoCuaChanged(bool value)
    {
        OnPropertyChanged(nameof(GhiChuNut));
        CapNhatChuCua();
    }

    [RelayCommand]
    private void MoHop()
    {
        MatKhau = "";
        HienMatKhau = false;
        LoiMatKhau = null;
        CoHoiMoCua = true;
    }

    [RelayCommand]
    private void Huy()
    {
        CoHoiMoCua = false;
        MatKhau = "";
    }

    [RelayCommand]
    private Task XacNhanAsync() => ChayAsync(async () =>
    {
        var giay = _dv.ChongDoan.GiayKhoaConLai(_nguoi.TenDangNhap);
        if (giay > 0) { LoiMatKhau = $"Nhập sai nhiều lần. Thử lại sau {giay} giây"; MatKhau = ""; return; }

        if (!await _dv.TaiKhoan.KiemTraMatKhauAsync(_nguoi.Id, MatKhau))
        {
            _dv.ChongDoan.GhiSai(_nguoi.TenDangNhap);
            _logger.LogWarning(SuKienLog.DangNhapSai, "Xác nhận mở cửa {TenDangNhap} sai mật khẩu", _nguoi.TenDangNhap);
            giay = _dv.ChongDoan.GiayKhoaConLai(_nguoi.TenDangNhap);
            LoiMatKhau = giay > 0 ? $"Nhập sai nhiều lần. Thử lại sau {giay} giây" : "Mật khẩu chưa đúng";
            MatKhau = "";
            return;
        }

        _dv.ChongDoan.GhiDung(_nguoi.TenDangNhap);
        CoHoiMoCua = false;
        MatKhau = "";
        var yeuCau = new YeuCauMoCua(_nguoi.Id, _nguoi.TenDangNhap, DuocMoCua, NguonLenh.Button) { HoTen = _nguoi.HoTen };
        var phanHoi = await _dv.DieuPhoi.MoCuaAsync(yeuCau);
        ThongBao = LoiBao(phanHoi);
        await NapMoGanDayAsync();
    }, "Không mở được cửa, vui lòng thử lại.");

    [RelayCommand]
    private Task BatTatAsync(ThietBiDong? dong) => ChayAsync(async () =>
    {
        if (dong is null) return;
        var yeuCau = new YeuCauDieuKhien(_nguoi.Id, _nguoi.TenDangNhap, _nguoi.VaiTro, dong.ThietBi,
            dong.Bat != true, NguonLenh.Button);
        var kq = await _dv.DieuPhoi.DieuKhienAsync(yeuCau);
        await NapLenhCuoiAsync();
        ThongBao = kq switch
        {
            _ when QuyTacDieuKhien.ThanhCong(kq) => null,
            KetQuaDieuKhien.KhongPhanHoi => "Đã gửi lệnh nhưng ESP32 chưa xác nhận",
            KetQuaDieuKhien.KhongCoQuyen => "Bạn chưa được cấp quyền điều khiển thiết bị này",
            KetQuaDieuKhien.QuatBiKhoa => "Gas đang cảnh báo, quạt giữ bật cho đến khi an toàn",
            _ => "Mất kết nối tới ESP32, chưa gửi được lệnh",
        };
    }, "Không gửi được lệnh, vui lòng thử lại.");

    [RelayCommand]
    private void DongThongBao() => ThongBao = null;

    private static string LoiBao(PhanHoiMoCua p) => p.KetQua switch
    {
        KetQuaMoCua.DaMo => "Đã mở cửa. Cửa tự đóng sau 5 giây",
        KetQuaMoCua.KhongCoQuyen => "Bạn chưa được cấp quyền mở cửa",
        KetQuaMoCua.ChoLai => "Vừa mở xong, chờ vài giây rồi thử lại",
        KetQuaMoCua.DangBan => "Hệ thống đang xử lý một lệnh khác",
        KetQuaMoCua.MatKetNoi => "Mất kết nối tới cửa, mở bằng vân tay hoặc PIN",
        KetQuaMoCua.KhongPhanHoi => "Cửa không phản hồi, mở bằng vân tay hoặc PIN",
        KetQuaMoCua.Esp32TuChoi => p.MaEsp32 switch
        {
            "KHOA_TAM" => "Cửa đang khoá tạm, thử lại sau",
            "TRE" => "Lệnh đến trễ, thử lại",
            "CHUA_CO_GIO" => "Cửa chưa đồng bộ giờ, mở bằng vân tay hoặc PIN",
            _ => "Mở bằng vân tay hoặc PIN tại cửa",
        },
        _ => "Đang mở cửa…",
    };

    private async Task TaiAsync()
    {
        try
        {
            var ds = await _dv.TaiKhoan.DanhSachAsync();
            DuocMoCua = ds.FirstOrDefault(t => t.Id == _nguoi.Id)?.DuocMoCua ?? false;
            await NapMoGanDayAsync();
            await NapLenhCuoiAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không nạp được dữ liệu màn Thiết bị & Cửa");
        }
    }

    // Loi CSDL chi lam mat dong phu, khong anh huong cong tac
    private async Task NapLenhCuoiAsync()
    {
        try
        {
            var ds = await _nhatKy.LenhCuoiThietBiAsync();
            foreach (var d in ThietBiDong)
                d.LenhGanNhat = ds.FirstOrDefault(l => l.ThietBi == d.ThietBi) is { } l ? NhanLichSu.DongPhuLenh(l) : "";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không nạp được lệnh gần nhất của đèn và quạt");
        }
    }

    private async Task NapMoGanDayAsync()
    {
        var ds = await _nhatKy.MoCuaGanDayAsync(5);
        MoGanDay.Clear();
        foreach (var l in ds) MoGanDay.Add(new LanMoCuaDong(l));
        CapNhatChuCua();
    }

    private void KhiTrangThaiDoi(object? sender, EventArgs e) =>
        Application.Current?.Dispatcher.InvokeAsync(CapNhatTrangThai);

    private void CapNhatTrangThai()
    {
        CapNhatKetNoi();
        ChuTrangThaiCua = !_dv.Mqtt.Esp32Online ? "Chưa rõ" : _dv.Mqtt.Cua switch
        {
            TrangThaiCua.Dong => "Đang đóng",
            TrangThaiCua.Mo => "Đang mở",
            _ => "Chưa rõ",
        };
        CapNhatChuCua();
    }

    private void CapNhatChuCua()
    {
        bool mo = _dv.Mqtt.Esp32Online && _dv.Mqtt.Cua == TrangThaiCua.Mo;
        // Che do mock khong ap dung cho cua: can ESP32 online that
        NutCuaBam = !_dv.Mqtt.QuaUsb && DuocMoCua && MqttKetNoi && Esp32Online && !mo;
        ChuNutCua = mo ? "Đang mở…" : "Mở cửa";
        if (!_dv.Mqtt.Esp32Online)
        {
            DongCua1 = "Cần kết nối MQTT với ESP32 để mở từ app";
            DongCua2 = "Vân tay và keypad vẫn mở được tại cửa";
        }
        else if (mo)
        {
            DongCua1 = "Tự đóng sau 3 giây";
            DongCua2 = MoGanDay.Count > 0 ? "Mở bởi " + MoGanDay[0].Chu + " · " + MoGanDay[0].Gio : "";
        }
        else
        {
            DongCua1 = "Tự đóng sau 5 giây · lệnh hết hạn sau 10 giây";
            DongCua2 = "Sai 3 lần ở keypad → khóa tạm 10 giây";
        }
    }

    private void CapNhatKetNoi()
    {
        MqttKetNoi = _dv.Mqtt.DaKetNoi;
        Esp32Online = _dv.Mqtt.CoThietBi;
        DieuKhienDuoc = _dv.Mqtt.QuaUsb || MqttKetNoi && (Esp32Online || _dv.DieuPhoi.CheDoMock);
        _lucThay = Esp32Online ? DateTime.Now : _lucThay ?? _dv.Mqtt.MoiTruongCuoi?.Luc;
        Dai.Cap(Esp32Online, ChuMatEsp32, _lanDauCapNhat);
        _lanDauCapNhat = false;
        OnPropertyChanged(nameof(Esp32Chu));
        OnPropertyChanged(nameof(MqttChu));
        OnPropertyChanged(nameof(MatEsp32));
        OnPropertyChanged(nameof(ChuMatEsp32));
        OnPropertyChanged(nameof(GasCanhBao));
        string luc = Esp32Online ? "" : _lucThay?.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        bool doi = false;
        foreach (var d in ThietBiDong)
        {
            var bat = _dv.Mqtt.TrangThaiThietBi(d.ThietBi);
            doi |= bat != d.Bat;
            d.Bat = bat;
            d.CapNhatLuc = luc;
            d.BiKhoa = d.ThietBi == ThietBi.Quat && _dv.Mqtt.QuatBiKhoaGas;
            d.DieuKhienDuoc = DieuKhienDuoc && !d.BiKhoa;
        }
        if (doi) _ = NapLenhCuoiAsync();
    }

    public void Dispose()
    {
        _dv.Mqtt.TrangThaiDoi -= KhiTrangThaiDoi;
        Dai.Dispose();
    }
}

// Mot dong trong "5 lan mo gan nhat": "Truong · khuon mat 20:12"
public sealed class LanMoCuaDong(LanMoCua l)
{
    public string Chu { get; } = $"{l.TenDangNhap ?? "—"} · {Nguon(l.Nguon)}";
    public string Gio { get; } = l.ThoiGian.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    private static string Nguon(NguonLenh n) => n switch
    {
        NguonLenh.Face => "khuôn mặt",
        NguonLenh.Voice => "giọng nói",
        NguonLenh.Button => "app",
        _ => "Blynk",
    };
}
