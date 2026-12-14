namespace SmartHome.Models;

// Anh mau BGR 3 kenh, moi dong Rong * 3 byte.
public sealed record KhungHinh(byte[] Bgr, int Rong, int Cao);
