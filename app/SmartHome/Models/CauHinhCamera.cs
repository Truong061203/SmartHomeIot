namespace SmartHome.Models;

// Doc tu muc "Camera" trong appsettings.json. Danh sach camera nam trong data/settings.json.
public sealed class CauHinhCamera
{
    public int Rong { get; set; } = 1280;
    public int Cao { get; set; } = 720;
    public bool DungMjpg { get; set; } = true;
    public double FpsHienThi { get; set; } = 30;
    public double FpsNhanDien { get; set; } = 5;
}
