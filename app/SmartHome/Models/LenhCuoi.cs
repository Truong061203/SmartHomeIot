namespace SmartHome.Models;

// Lenh thanh cong gan nhat cua mot den/quat, cho dong phu o man Thiet bi
public sealed record LenhCuoi(ThietBi ThietBi, string Lenh, DateTime ThoiGian, string? TenDangNhap, NguonLenh Nguon);
