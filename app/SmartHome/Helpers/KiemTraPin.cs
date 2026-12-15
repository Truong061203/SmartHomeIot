namespace SmartHome.Helpers;

// Kiem tra form Doi PIN chung truoc khi gui MQTT va dich ma ket qua ESP32 sang cau cho nguoi dung
public static class KiemTraPin
{
    // null khi hop le
    public static string? Kiem(string cu, string moi, string nhapLai)
    {
        if (cu.Length == 0) return "Nhập PIN hiện tại hoặc Master PIN.";
        if (moi.Length is < 4 or > 6 || !moi.All(char.IsAsciiDigit)) return "PIN mới gồm 4–6 chữ số.";
        if (moi == cu) return "PIN mới phải khác PIN hiện tại.";
        if (moi != nhapLai) return "Nhập lại PIN mới chưa khớp.";
        return null;
    }

    public static string DichKetQua(string kq) => kq switch
    {
        "SAI_PIN_CU" => "PIN hiện tại hoặc Master PIN không đúng. Sai 3 lần ESP32 sẽ khóa tạm.",
        "KHOA_TAM" => "ESP32 đang khóa tạm vì nhập sai nhiều lần. Thử lại sau ít phút.",
        "TRE" or "HAN_LENH_TU_XA" => "Lệnh đến ESP32 quá trễ nên bị bỏ. Thử lại.",
        "CHUA_CO_GIO" => "ESP32 chưa lấy được giờ mạng. Thử lại sau.",
        "LOAI_SAI" => "ESP32 từ chối loại PIN này.",
        _ => $"ESP32 từ chối đổi PIN (mã {kq}).",
    };
}
