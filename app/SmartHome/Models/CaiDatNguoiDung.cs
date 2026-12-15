namespace SmartHome.Models;

// Noi dung data/settings.json: phan nguoi dung doi tren app (appsettings.json la cau hinh cai dat san).
public sealed class CaiDatNguoiDung
{
    public List<CameraNguon> Camera { get; set; } = [];

    // null = chua chinh lan nao, dung appsettings.json
    public ThamSoHeThong? ThamSo { get; set; }

    // Token Blynk ma hoa DPAPI (base64); null = chua nhap
    public string? BlynkToken { get; set; }
}
