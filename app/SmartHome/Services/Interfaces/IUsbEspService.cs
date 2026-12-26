using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Doi Wi-Fi / dia chi broker cua ESP32 qua cap USB (mat khau Wi-Fi khong duoc ghi log)
public interface IUsbEspService
{
    string[] CongHienTai();
    // Thu handshake tren cong USB, bo qua Bluetooth
    Task<KetQuaTimEsp> TimEspAsync(CancellationToken ct = default);

    Task<KetQuaUsb> QuetWifiAsync(string cong, CancellationToken ct = default);

    // ESP32 chi luu khi vao duoc mang va toi duoc broker; sai thi giu cau hinh cu
    Task<KetQuaUsb> KetNoiAsync(string cong, string ssid, string matKhau, string broker, CancellationToken ct = default);
}
