namespace SmartHome.Models;

// Mot mang Wi-Fi ESP32 quet duoc (chi mang 2,4 GHz)
public sealed record MangWifi(string Ssid, int Rssi, bool CoKhoa);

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

// CongBan: ten cac cong dang bi chuong trinh khac giu (vd Serial Monitor)
public sealed record KetQuaTimEsp(IReadOnlyList<EspUsb> Esp, IReadOnlyList<string> CongBan);

public sealed record KetQuaUsb(LoiUsb Loi, string Ip = "", IReadOnlyList<MangWifi>? Mang = null)
{
    public bool Ok => Loi == LoiUsb.KhongCo;
    public IReadOnlyList<MangWifi> DanhSachMang => Mang ?? [];
}
