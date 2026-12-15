namespace SmartHome.Models;

// Mot ban tin home/moitruong cua ESP32. TrangThaiGas: AN_TOAN, CANH_BAO hoac THONG_GIO.
public sealed record MoiTruong(double NhietDo, double DoAm, int Gas, string TrangThaiGas, DateTime Luc);
