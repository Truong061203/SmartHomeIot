namespace SmartHome.Models;

// Mot anh dang ky cua mot nguoi (embedding 512 so da chuan hoa L2). Moi nguoi dang ky 1 mau.
// HoTen de hien tren Kiosk; TenDangNhap de ghi log va gui MQTT (khong dau).
public sealed record MauKhuonMat(int NguoiDungId, string TenDangNhap, bool DuocMoCua, float[] Embedding, string HoTen = "");
