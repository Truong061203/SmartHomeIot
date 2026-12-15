namespace SmartHome.Models;

// Mot dong tren man Thanh vien. CoMatKhau = co tai khoan dang nhap app; SoAnh dem tu bang khuon_mat.
public sealed record ThanhVien(
    int Id, string TenDangNhap, string HoTen, VaiTro VaiTro, bool DuocMoCua, bool DangHoatDong, bool CoMatKhau, int SoAnh);

// Sua thong tin: khong co ten dang nhap vi ten khong doi duoc sau khi tao
public sealed record ThongTinSuaThanhVien(int Id, string HoTen, VaiTro VaiTro, bool DuocMoCua);

public enum KetQuaQuanLy { ThanhCong, KhongTimThay, AdminCuoi, MatKhauNgan, ThieuHoTen, AdminThieuMatKhau }
