namespace SmartHome.Models;

// Doc tu muc "NhanDien" trong appsettings.json (CLAUDE.md goc muc 8).
public sealed class CauHinhNhanDien
{
    public double Nguong { get; set; } = 0.45;
    public int SoKhungLienTiep { get; set; } = 3;
    public int ChoGiay { get; set; } = 10;
    public int MatNhoNhatPx { get; set; } = 80;
}
