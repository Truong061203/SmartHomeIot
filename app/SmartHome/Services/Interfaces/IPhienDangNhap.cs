using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Nguoi dang dang nhap, dung chung toan app (Singleton)
public interface IPhienDangNhap
{
    NguoiDungPhien? HienTai { get; }
    void Dat(NguoiDungPhien? nguoiDung);
    event EventHandler? ThayDoi;
}
