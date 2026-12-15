using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Ket noi Mosquitto, tu noi lai, giu trang thai ESP32 va cua. Chi bo dieu phoi duoc goi GuiAsync.
public interface IMqttService
{
    bool DaKetNoi { get; }

    // home/esp32/status = online (Last Will doi thanh offline khi ESP32 rot)
    bool Esp32Online { get; }

    TrangThaiCua Cua { get; }

    // Trang thai den/quat theo topic state (retained) cua ESP32; null khi chua biet (mat broker, chua nhan)
    bool? TrangThaiThietBi(ThietBi thietBi);

    // Gas dang Canh bao hoac Thong gio: firmware giu quat bat, khong nhan lenh tat
    bool QuatBiKhoaGas { get; }

    // Ban tin home/moitruong moi nhat nhan truc tiep (khong tinh tin retained); null khi chua nhan
    MoiTruong? MoiTruongCuoi { get; }

    // Gui mot tin; false khi chua noi broker hoac gui loi
    Task<bool> GuiAsync(string topic, string payload, CancellationToken ct = default);

    // Bao khi DaKetNoi, Esp32Online hoac Cua doi (goi tu thread nen)
    event EventHandler? TrangThaiDoi;

    // Bao khi ESP32 tra ket qua lenh cua (goi tu thread nen)
    event EventHandler<KetQuaCuaEsp32>? CoKetQuaCua;

    // Bao khi ESP32 tra ket qua doi PIN (home/cua/pin/ketqua; goi tu thread nen)
    event EventHandler<KetQuaCuaEsp32>? CoKetQuaPin;
}
