namespace SmartHome.Models;

// Mot dong o o "GẦN ĐÂY" cua Kiosk (K14): noi dung ben trai, gio ben phai
public sealed record SuKienGanDay(string NoiDung, DateTime ThoiGian)
{
    public string Gio => ThoiGian.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}
