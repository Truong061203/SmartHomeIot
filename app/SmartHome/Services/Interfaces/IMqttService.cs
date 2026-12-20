using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Ket noi Mosquitto, tu noi lai, giu trang thai ESP32 va cua. Chi bo dieu phoi duoc goi GuiAsync.
public interface IMqttService
{
    bool DaKetNoi { get; }
    bool QuaUsb => false;
    bool CoThietBi => Esp32Online || QuaUsb;
    Task<bool> GuiUsbAsync(ThietBi tb, bool bat, CancellationToken ct) => Task.FromResult(false);

    // home/esp32/status = online (Last Will doi thanh offline khi ESP32 rot)
    bool Esp32Online { get; }

    TrangThaiCua Cua { get; }

    // Trang thai den/quat theo topic state (retained) cua ESP32; null khi chua biet (mat broker, chua nhan)
    bool? TrangThaiThietBi(ThietBi thietBi);

    // Chỉ trả trạng thái từ topic state, bỏ qua dữ liệu giả lập.
    bool? TrangThaiTuEsp32(ThietBi thietBi);

    // Che do mock khi ESP32 offline: ghi trang thai theo lenh vua gui de giao dien doi theo.
    // Tin state that cua ESP32 se ghi de khi ESP32 online lai.
    void GhiTrangThaiGiaLap(ThietBi thietBi, bool bat);

    // Gas dang Canh bao hoac Thong gio: firmware giu quat bat, khong nhan lenh tat
    bool QuatBiKhoaGas { get; }

    // Ban tin home/moitruong moi nhat nhan truc tiep (khong tinh tin retained); null khi chua nhan
    MoiTruong? MoiTruongCuoi { get; }

    // Gui mot tin; false khi chua noi broker hoac gui loi
    Task<bool> GuiAsync(string topic, string payload, CancellationToken ct = default);

    // Bao khi DaKetNoi, Esp32Online hoac Cua doi (goi tu thread nen)
    event EventHandler? TrangThaiDoi;

    // Bao khi ESP32 vua doi den/quat (goi tu thread nen). Bo qua tin retained cu va trang thai gia lap.
    event EventHandler<TrangThaiMoi>? CoTrangThaiMoi;

    // Bao khi ESP32 tra ket qua lenh cua (goi tu thread nen)
    event EventHandler<KetQuaCuaEsp32>? CoKetQuaCua;

    // Bao khi ESP32 tra ket qua doi PIN (home/cua/pin/ketqua; goi tu thread nen)
    event EventHandler<KetQuaCuaEsp32>? CoKetQuaPin;

    // Bao khi ESP32 gui home/canhbao loai DOT_NHAP: sai PIN/van tay qua 3 lan (goi tu thread nen)
    event EventHandler? CoDotNhap;
}
