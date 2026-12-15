namespace SmartHome.Models;

// Nguoi dang dang nhap app, khong chua mat khau
public sealed record NguoiDungPhien(int Id, string TenDangNhap, string HoTen, VaiTro VaiTro);
