using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Options;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.ViewModels;

// Gom cac dich vu phan cua de constructor Kiosk khong qua 4 tham so
public sealed record KioskCua(IDieuPhoiService DieuPhoi, IMqttService Mqtt, IOptions<CauHinhNhanDien> NhanDien);

// Mau dong phu o hop loi chao
public enum LoaiPhuDe { Thuong, ThanhCong, CanhBao, TuChoi }

// Phan cua cua Kiosk: chip ESP32/MQTT/Cua, bang mat ket noi (K18), loi bao ket qua mo cua (K16, K18).
public sealed partial class KioskViewModel
{
    private static readonly TimeSpan GiuLoiBao = TimeSpan.FromSeconds(5);

    private DateTime _hetHanLoiBao;

    // Ket qua mo cua dang hien; null khi het han
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieuDe), nameof(PhuDe), nameof(LoaiPhuDe))]
    private SuKienMoCua? _cuaGanNhat;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MatKetNoiCua), nameof(ChipEsp32))]
    private bool _mqttKetNoi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MatKetNoiCua), nameof(ChipEsp32))]
    private bool _esp32Online;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChipCua))]
    private TrangThaiCua _cua;

    public bool MatKetNoiCua => !MqttKetNoi || !Esp32Online;

    public string ChipEsp32 => Esp32Online && MqttKetNoi ? "ESP32 online" : "ESP32 offline";

    public string ChipCua => Cua switch
    {
        TrangThaiCua.Mo => "Cửa: đang mở",
        TrangThaiCua.Dong => "Cửa: đã đóng",
        _ => "Cửa: không rõ",
    };

    public LoaiPhuDe LoaiPhuDe => CoHinh && CuaGanNhat is { } c
        ? c.PhanHoi.KetQua switch
        {
            KetQuaMoCua.DangGui => LoaiPhuDe.Thuong,
            KetQuaMoCua.DaMo => LoaiPhuDe.ThanhCong,
            _ => LoaiPhuDe.CanhBao,
        }
        : LaNguoiLa ? LoaiPhuDe.TuChoi : LaKhongChac ? LoaiPhuDe.CanhBao : LoaiPhuDe.Thuong;

    private string? TieuDeCua => CuaGanNhat?.PhanHoi.KetQua switch
    {
        null => null,
        KetQuaMoCua.DangGui or KetQuaMoCua.DaMo or KetQuaMoCua.KhongCoQuyen => $"Xin chào, {TenNguoiMo(CuaGanNhat)}",
        KetQuaMoCua.KhongPhanHoi => "Cửa không phản hồi",
        _ => "Chưa mở được cửa",
    };

    private string? PhuDeCua => CuaGanNhat?.PhanHoi switch
    {
        null => null,
        { KetQua: KetQuaMoCua.DangGui } => "Đang mở cửa…",
        { KetQua: KetQuaMoCua.DaMo } => $"Đã mở cửa · nhận diện tiếp sau {GiayConLai()} giây",
        { KetQua: KetQuaMoCua.KhongCoQuyen } => "Bạn không có quyền mở cửa",
        { KetQua: KetQuaMoCua.Esp32TuChoi } p => LyDoEsp32(p.MaEsp32),
        _ => "Mở bằng vân tay hoặc PIN tại cửa",
    };

    private static string TenNguoiMo(SuKienMoCua s) =>
        string.IsNullOrWhiteSpace(s.YeuCau.HoTen) ? s.YeuCau.TenDangNhap : s.YeuCau.HoTen;

    private static string LyDoEsp32(string? ma) => ma switch
    {
        "KHOA_TAM" => "Cửa đang khoá tạm, thử lại sau",
        "TRE" => "Lệnh đến trễ, thử lại",
        "CHUA_CO_GIO" => "Cửa chưa đồng bộ giờ, mở bằng vân tay hoặc PIN",
        _ => "Mở bằng vân tay hoặc PIN tại cửa",
    };

    private int GiayConLai() => Math.Max(0, (int)Math.Ceiling((_hetHanLoiBao - DateTime.UtcNow).TotalSeconds));

    // Thread nen cua bo dieu phoi
    private void KhiCoKetQuaMoCua(object? sender, SuKienMoCua suKien) =>
        _dispatcher.InvokeAsync(() =>
        {
            _hetHanLoiBao = DateTime.UtcNow + (suKien.PhanHoi.KetQua == KetQuaMoCua.DaMo ? _choMoLai : GiuLoiBao);
            CuaGanNhat = suKien;
        });

    private void KhiMqttDoi(object? sender, EventArgs e) => _dispatcher.InvokeAsync(DocTrangThaiMqtt);

    private void DocTrangThaiMqtt()
    {
        MqttKetNoi = _mqtt.DaKetNoi;
        Esp32Online = _mqtt.Esp32Online;
        Cua = _mqtt.Cua;
    }

    // Goi moi giay: dem nguoc "nhan dien tiep sau N giay", het han thi tro ve loi chao thuong
    private void CapNhatLoiBaoCua()
    {
        if (CuaGanNhat is null) return;
        if (DateTime.UtcNow >= _hetHanLoiBao) CuaGanNhat = null;
        else OnPropertyChanged(nameof(PhuDe));
    }
}
