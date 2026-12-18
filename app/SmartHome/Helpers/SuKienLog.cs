using Microsoft.Extensions.Logging;

namespace SmartHome.Helpers;

/// <summary>
/// Ma su kien co dinh cho log, de loc nhanh trong file log (tim "[CUA_MO]").
/// Ten khop firmware/DB, tieng Viet khong dau. Them ma moi khi that su can, khong doi so da co.
/// Dung: <c>_logger.LogInformation(SuKienLog.CuaMo, "Mo cua boi {NguoiDung}", ten);</c>
/// </summary>
public static class SuKienLog
{
    // 1xx: ung dung
    public static readonly EventId KhoiDong = new(100, "KHOI_DONG");
    public static readonly EventId Tat = new(101, "TAT");
    public static readonly EventId LoiKhongBat = new(102, "LOI_KHONG_BAT");
    public static readonly EventId NapCauHinh = new(103, "NAP_CAU_HINH");

    // 2xx: MQTT va ESP32
    public static readonly EventId KetNoiBroker = new(200, "KET_NOI_BROKER");
    public static readonly EventId MatBroker = new(201, "MAT_BROKER");
    public static readonly EventId Esp32Online = new(202, "ESP32_ONLINE");
    public static readonly EventId Esp32Offline = new(203, "ESP32_OFFLINE");

    // 3xx: cua va PIN
    public static readonly EventId CuaMo = new(300, "CUA_MO");
    public static readonly EventId CuaDong = new(301, "CUA_DONG");
    public static readonly EventId LenhBiChan = new(302, "LENH_BI_CHAN");
    public static readonly EventId DoiPin = new(303, "DOI_PIN");
    public static readonly EventId DieuKhienThietBi = new(304, "DIEU_KHIEN_THIET_BI");

    // 4xx: tai khoan va an ninh
    public static readonly EventId DangNhap = new(400, "DANG_NHAP");
    public static readonly EventId DangNhapSai = new(401, "DANG_NHAP_SAI");
    public static readonly EventId NguoiLa = new(402, "NGUOI_LA");
    public static readonly EventId NhanRa = new(403, "NHAN_RA");
    public static readonly EventId KhoaTamMatKhau = new(404, "KHOA_TAM_MAT_KHAU");
    public static readonly EventId KhongChacLaAi = new(405, "KHONG_CHAC_LA_AI");
    public static readonly EventId DotNhap = new(406, "DOT_NHAP");

    // 5xx: moi truong
    public static readonly EventId CanhBaoGas = new(500, "CANH_BAO_GAS");

    // 6xx: camera
    public static readonly EventId CameraMo = new(600, "CAMERA_MO");
    public static readonly EventId CameraMatHinh = new(601, "CAMERA_MAT_HINH");
    public static readonly EventId CameraCoHinhLai = new(602, "CAMERA_CO_HINH_LAI");
    public static readonly EventId CameraTat = new(603, "CAMERA_TAT");
}
