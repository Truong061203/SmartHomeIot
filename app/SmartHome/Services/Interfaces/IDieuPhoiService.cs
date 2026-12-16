using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Bo dieu phoi: moi lenh thiet bi di qua day de kiem quyen, an toan, ghi nhat_ky_lenh roi moi gui MQTT
public interface IDieuPhoiService
{
    // Khong nem exception cho viec binh thuong (khong quyen, mat ket noi, het gio): tra ket qua
    Task<PhanHoiMoCua> MoCuaAsync(YeuCauMoCua yeuCau, CancellationToken ct = default);

    // Bat/tat den, quat (khong dung cho Cua). Chi gui lenh; trang thai that doc tu IMqttService.TrangThaiThietBi
    Task<KetQuaDieuKhien> DieuKhienAsync(YeuCauDieuKhien yeuCau, CancellationToken ct = default);

    // Bao luc bat dau gui (DangGui) va luc co ket qua; goi tu thread nen. ChoLai khong bao.
    event EventHandler<SuKienMoCua>? CoKetQuaMoCua;

    // true (muc DieuPhoi:CheDoMock trong appsettings.json) = DieuKhienAsync van gui den/quat du ESP32 offline, de test khi chua co mach
    bool CheDoMock { get; }
}
