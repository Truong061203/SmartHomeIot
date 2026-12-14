namespace SmartHome.Models;

public enum LoaiNguonCamera
{
    Webcam,
    Video,
    Anh,
}

// Mot camera trong data/settings.json.
public sealed class CameraNguon
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Ten { get; set; } = "";

    public LoaiNguonCamera Loai { get; set; }

    // Webcam: so thu tu trong Windows ("0"); Video, Anh: duong dan file
    public string Nguon { get; set; } = "";

    // Webcam: dinh danh thiet bi cua Windows, de tim lai dung webcam khi so thu tu doi
    public string? DuongDanThietBi { get; set; }

    // null = dung muc mac dinh trong appsettings.json
    public int? Rong { get; set; }

    public int? Cao { get; set; }

    public bool LapLai { get; set; } = true;

    // Chi mot camera bat mot luc; mo app thi camera dang bat tu chay lai
    public bool DangBat { get; set; }

    public DateTime ThemLuc { get; set; } = DateTime.Now;
}
