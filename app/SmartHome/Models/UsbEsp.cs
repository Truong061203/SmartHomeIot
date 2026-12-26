namespace SmartHome.Models;

// Mot mang Wi-Fi ESP32 quet duoc (chi mang 2,4 GHz)
public sealed record MangWifi(string Ssid, int Rssi, bool CoKhoa)
{
    public string BaoMat => CoKhoa ? "Có mật khẩu" : "Mạng mở";
}

// ESP32 tra loi handshake tren mot cong COM
public sealed record EspUsb(string Cong, string Ten, string PhienBan, bool DaCauHinh);

public enum LoiUsb
{
    KhongCo,
    KhongTraLoi,
    CongBan,
    SaiMatKhau,
    KhongThayMang,
    HetGio,
    KhongToiBroker,
    LenhSai,
    KhongGhiDuoc,   // ghi vao cong qua thoi gian (vd cong Bluetooth ao khong co thiet bi)
}

// Mot cong COM tren laptop. MoTa lay tu Windows (vd "Silicon Labs CP210x USB to UART Bridge").
// Esp != null khi ESP32 tra loi handshake tren cong nay
public sealed record CongCom(string Cong, string MoTa, bool QuaUsb, EspUsb? Esp)
{
    private string TenGon => MoTa.Replace(" USB to UART Bridge", "", StringComparison.OrdinalIgnoreCase);
    public string HienThi => Esp is null ? $"{Cong} · {TenGon}" : $"{Cong} · {TenGon} · FW {Esp.PhienBan}";
}

// DanhSach: cong USB; CongBan: ten cac cong dang bi chuong trinh khac giu (vd Serial Monitor)
public sealed record KetQuaTimEsp(IReadOnlyList<CongCom> DanhSach, IReadOnlyList<string> CongBan);

public sealed record KetQuaUsb(LoiUsb Loi, string Ip = "", IReadOnlyList<MangWifi>? Mang = null, string TrangThai = "")
{
    public bool Ok => Loi == LoiUsb.KhongCo;
    public IReadOnlyList<MangWifi> DanhSachMang => Mang ?? [];
}
