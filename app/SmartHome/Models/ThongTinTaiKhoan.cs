namespace SmartHome.Models;

// Du lieu nhap khi tao tai khoan
public sealed record ThongTinTaiKhoan(string TenDangNhap, string MatKhau, string HoTen, VaiTro VaiTro, bool DuocMoCua);
