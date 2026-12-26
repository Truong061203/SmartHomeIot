using System.Text.Encodings.Web;
using System.Text.Json;
using SmartHome.Models;

namespace SmartHome.Services.Usb;

// Tao lenh va doc phan hoi JSON (mot dong) cua ESP32 qua USB. Thuan logic, khong dung cong COM.
public static class UsbPhanHoi
{
    // Mac dinh System.Text.Json doi " thanh \u0022, bo parser tren ESP32 chi hieu \" va \\
    private static readonly JsonSerializerOptions TuyChon = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string TaoLenh(int id, string cmd, string? ssid = null, string? matKhau = null, string? broker = null)
    {
        var d = new Dictionary<string, object> { ["v"] = 1, ["id"] = id, ["cmd"] = cmd };
        if (ssid is not null) d["ssid"] = ssid;
        if (matKhau is not null) d["pass"] = matKhau;
        if (broker is not null) d["broker"] = broker;
        return JsonSerializer.Serialize(d, TuyChon);
    }

    // Dong log thuong cua ESP32 bat dau bang '[', chi dong '{' la phan hoi
    public static bool LaPhanHoi(string dong, int id)
    {
        if (!dong.StartsWith('{')) return false;
        try
        {
            using var doc = JsonDocument.Parse(dong);
            return doc.RootElement.TryGetProperty("id", out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int x) && x == id;
        }
        catch (JsonException) { return false; }
    }

    public static EspUsb? DocHandshake(string dong, string cong)
    {
        if (!Doc(dong, out var r) || !Ok(r) || LayChuoi(r, "name") != "SmartHome") return null;
        return new EspUsb(cong, "SmartHome", LayChuoi(r, "fw"), r.TryGetProperty("configured", out var c) && c.ValueKind == JsonValueKind.True);
    }

    internal static string DocTrangThai(string? dong)
    {
        if (dong == null || !Doc(dong, out var r) || !Ok(r)) return "";
        if (!r.TryGetProperty("wifi", out var wifi) || wifi.ValueKind != JsonValueKind.True)
            return "ESP32 chưa kết nối Wi-Fi";
        bool broker = r.TryGetProperty("broker", out var b) && b.ValueKind == JsonValueKind.True;
        return $"Wi-Fi {LayChuoi(r, "ssid")}   ·   IP {LayChuoi(r, "ip")}   ·   MQTT {(broker ? "đã kết nối" : "chưa kết nối")}";
    }

    public static KetQuaUsb DocQuet(string dong)
    {
        if (!Doc(dong, out var r)) return new KetQuaUsb(LoiUsb.KhongTraLoi);
        if (!Ok(r)) return new KetQuaUsb(DocLoi(r));
        var ds = new List<MangWifi>();
        if (r.TryGetProperty("list", out var list) && list.ValueKind == JsonValueKind.Array)
            foreach (var m in list.EnumerateArray())
            {
                string ten = LayChuoi(m, "ssid");
                if (ten.Length == 0) continue;
                int rssi = m.TryGetProperty("rssi", out var s) && s.TryGetInt32(out int x) ? x : -100;
                ds.Add(new MangWifi(ten, rssi, m.TryGetProperty("locked", out var k) && k.ValueKind == JsonValueKind.True));
            }
        // Trung ten (nhieu bo phat) chi giu cai manh nhat
        var gon = ds.GroupBy(m => m.Ssid).Select(g => g.MaxBy(m => m.Rssi)!).OrderByDescending(m => m.Rssi).ToList();
        return new KetQuaUsb(LoiUsb.KhongCo, Mang: gon);
    }

    public static KetQuaUsb DocKetNoi(string dong)
    {
        if (!Doc(dong, out var r)) return new KetQuaUsb(LoiUsb.KhongTraLoi);
        return Ok(r) ? new KetQuaUsb(LoiUsb.KhongCo, LayChuoi(r, "ip")) : new KetQuaUsb(DocLoi(r));
    }

    private static LoiUsb DocLoi(JsonElement r) => LayChuoi(r, "err") switch
    {
        "WRONG_PASS" => LoiUsb.SaiMatKhau,
        "NO_AP" => LoiUsb.KhongThayMang,
        "NO_BROKER" => LoiUsb.KhongToiBroker,
        "TIMEOUT" => LoiUsb.HetGio,
        _ => LoiUsb.LenhSai,
    };

    private static bool Doc(string dong, out JsonElement goc)
    {
        goc = default;
        try
        {
            goc = JsonDocument.Parse(dong).RootElement.Clone();
            return goc.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException) { return false; }
    }

    private static bool Ok(JsonElement r) => r.TryGetProperty("ok", out var v) && v.ValueKind == JsonValueKind.True;

    private static string LayChuoi(JsonElement r, string khoa) =>
        r.TryGetProperty(khoa, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}
