using SmartHome.Models;
using SmartHome.Services.Security;

namespace SmartHome.Services.DieuPhoi;

// Luat bat/tat den, quat: thuan, khong goi MQTT hay DB. Cua di theo QuyTacMoCua.
public static class QuyTacDieuKhien
{
    // null = duoc gui
    public static KetQuaDieuKhien? KiemTra(YeuCauDieuKhien yeuCau, bool mqttVaEsp32Online, bool quatBiKhoaGas = false)
    {
        if (yeuCau.ThietBi == ThietBi.Cua) return KetQuaDieuKhien.KhongHopLe;
        if (!PhanQuyen.DuocDieuKhien(yeuCau.VaiTro, yeuCau.ThietBi)) return KetQuaDieuKhien.KhongCoQuyen;
        if (!mqttVaEsp32Online) return KetQuaDieuKhien.MatKetNoi;
        if (yeuCau.ThietBi == ThietBi.Quat && !yeuCau.Bat && quatBiKhoaGas) return KetQuaDieuKhien.QuatBiKhoa;
        return null;
    }

    public static string Lenh(bool bat) => bat ? "ON" : "OFF";

    public static bool ThanhCong(KetQuaDieuKhien kq) =>
        kq is KetQuaDieuKhien.DaGui or KetQuaDieuKhien.DaXacNhan or KetQuaDieuKhien.DaSan;

    public static (KetQuaLenh, string?) VaoNhatKy(KetQuaDieuKhien kq) => kq switch
    {
        KetQuaDieuKhien.DaGui or KetQuaDieuKhien.DaXacNhan => (KetQuaLenh.Ok, null),
        KetQuaDieuKhien.DaSan => (KetQuaLenh.Ok, "Thiết bị đã ở trạng thái này"),
        KetQuaDieuKhien.KhongPhanHoi => (KetQuaLenh.KhongPhanHoi, "ESP32 chưa xác nhận"),
        KetQuaDieuKhien.KhongCoQuyen => (KetQuaLenh.Chan, "Không có quyền"),
        KetQuaDieuKhien.MatKetNoi => (KetQuaLenh.Loi, "Mất kết nối"),
        KetQuaDieuKhien.QuatBiKhoa => (KetQuaLenh.Chan, "Gas đang cảnh báo, quạt giữ bật"),
        _ => (KetQuaLenh.Chan, "Thiết bị không hợp lệ"),
    };
}
