namespace SmartHome.Models;

// Mot dong "mo cua gan day": ten nguoi (null neu khong biet), nguon lenh, gio mo
public sealed record LanMoCua(string? TenDangNhap, NguonLenh Nguon, DateTime ThoiGian);
