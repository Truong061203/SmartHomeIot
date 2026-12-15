using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Chay nhan dien tren khung CoKhungNhanDien cua camera chinh, ke ca khi khong mo Kiosk.
public interface INhanDienService
{
    bool SanSang { get; }

    // So khung/giay model xu ly duoc, 0 khi khong co khung
    double FpsXuLy { get; }

    // Goi tren thread nhan dien
    event EventHandler<KetQuaNhanDien>? CoKetQua;
}
