using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Tai khoan dang nhap app. Sai mat khau, trung ten... tra ket qua, khong nem exception.
public interface ITaiKhoanService
{
    Task<bool> CoAdminAsync();
    Task<KetQuaTaoTaiKhoan> TaoAsync(ThongTinTaiKhoan tt);
    // null khi sai ten/mat khau hoac tai khoan bi khoa
    Task<NguoiDungPhien?> DangNhapAsync(string ten, string matKhau);
    // Tam bo qua dang nhap (appsettings BoQuaDangNhap): lay admin dau tien con hoat dong, null neu chua co
    Task<NguoiDungPhien?> LayAdminDauTienAsync();
    // Hoi lai mat khau truoc khi mo cua tu app
    Task<bool> KiemTraMatKhauAsync(int nguoiDungId, string matKhau);

    // Man Thanh vien. Khong cho xoa / khoa / ha quyen Admin cuoi cung (tra AdminCuoi).
    Task<IReadOnlyList<ThanhVien>> DanhSachAsync();
    Task<KetQuaQuanLy> SuaAsync(ThongTinSuaThanhVien tt);
    Task<KetQuaQuanLy> DatHoatDongAsync(int id, bool hoatDong);
    Task<KetQuaQuanLy> XoaAsync(int id);
    Task<KetQuaQuanLy> DatLaiMatKhauAsync(int id, string matKhau);
}
