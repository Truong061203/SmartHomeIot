using System.Text.Json;
using SmartHome.Models;

namespace SmartHome.Services.Mqtt;

// Topic theo firmware S6c va doc payload ESP32 gui len
public static class MqttPayload
{
    public const string TopicEsp32 = "home/esp32/status";
    public const string TopicCuaState = "home/cua/state";
    public const string TopicCuaKetQua = "home/cua/ketqua";
    public const string TopicMoiTruong = "home/moitruong";
    public const string TopicCanhBao = "home/canhbao";
    public const string TopicPinSet = "home/cua/pin/set";
    public const string TopicPinKetQua = "home/cua/pin/ketqua";

    private static readonly Dictionary<ThietBi, string> GocThietBi = new()
    {
        [ThietBi.DenPhongKhach] = "home/den/phongkhach",
        [ThietBi.DenPhongNgu] = "home/den/phongngu",
        [ThietBi.DenHanhLang] = "home/den/hanhlang",
        [ThietBi.Quat] = "home/quat",
    };

    // null voi Cua (cua co topic rieng)
    public static string? TopicSetThietBi(ThietBi t) => GocThietBi.TryGetValue(t, out var g) ? g + "/set" : null;
    public static string? TopicStateThietBi(ThietBi t) => GocThietBi.TryGetValue(t, out var g) ? g + "/state" : null;

    public static ThietBi? ThietBiTheoTopicState(string topic) =>
        GocThietBi.FirstOrDefault(x => x.Value + "/state" == topic) is { Value: not null } kv ? kv.Key : null;

    // ON / OFF; null khi payload la
    public static bool? DocBatTat(string payload) => payload.Trim() switch { "ON" => true, "OFF" => false, _ => null };

    public static readonly string[] TopicNghe =
    [
        TopicEsp32, TopicCuaState, TopicCuaKetQua, TopicMoiTruong, TopicPinKetQua, TopicCanhBao,
        .. GocThietBi.Keys.Select(t => TopicStateThietBi(t)!),
    ];

    // {"t":28.5,"h":72,"gas":640,"gas_state":"AN_TOAN"}; null khi thieu truong hoac sai dang
    public static MoiTruong? DocMoiTruong(string payload, DateTime luc)
    {
        try
        {
            using var json = JsonDocument.Parse(payload);
            var g = json.RootElement;
            if (g.ValueKind != JsonValueKind.Object
                || !g.TryGetProperty("t", out var t) || !g.TryGetProperty("h", out var h)
                || !g.TryGetProperty("gas", out var gas) || !g.TryGetProperty("gas_state", out var st)
                || t.ValueKind != JsonValueKind.Number || h.ValueKind != JsonValueKind.Number
                || gas.ValueKind != JsonValueKind.Number) return null;
            string trangThai = (st.GetString() ?? "").Trim().Replace(' ', '_').ToUpperInvariant();
            return new MoiTruong(t.GetDouble(), h.GetDouble(), gas.GetInt32(), trangThai, luc);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    // true khi gas_state la CANH_BAO hoac THONG_GIO (firmware bo qua lenh tat quat luc do); null khi payload hong
    public static bool? DocGasKhoaQuat(string payload)
    {
        try
        {
            using var json = JsonDocument.Parse(payload);
            var goc = json.RootElement;
            if (goc.ValueKind != JsonValueKind.Object || !goc.TryGetProperty("gas_state", out var g)) return null;
            string? s = g.GetString()?.Trim().Replace(' ', '_').ToUpperInvariant();
            return s switch { "AN_TOAN" => false, "CANH_BAO" or "THONG_GIO" => true, _ => null };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    public static TrangThaiCua DocCua(string payload) => payload.Trim() switch
    {
        "MO" => TrangThaiCua.Mo,
        "DONG" => TrangThaiCua.Dong,
        _ => TrangThaiCua.KhongRo,
    };

    // null khi payload khong dung dang {"by":"...","kq":"..."}
    public static KetQuaCuaEsp32? DocKetQuaCua(string payload)
    {
        try
        {
            using var json = JsonDocument.Parse(payload);
            var goc = json.RootElement;
            if (goc.ValueKind != JsonValueKind.Object) return null;
            string? by = goc.TryGetProperty("by", out var b) ? b.GetString() : null;
            string? kq = goc.TryGetProperty("kq", out var k) ? k.GetString() : null;
            return by is null || kq is null ? null : new KetQuaCuaEsp32(by, kq);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    // {"type":"GAS"|"DOT_NHAP","ts":...} -> type; null khi sai dang
    public static string? DocLoaiCanhBao(string payload)
    {
        try
        {
            using var json = JsonDocument.Parse(payload);
            var goc = json.RootElement;
            return goc.ValueKind == JsonValueKind.Object && goc.TryGetProperty("type", out var t) ? t.GetString() : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    // Lenh doi PIN cua chung: {"loai":"CUA","old":..,"new":..,"by":..,"ts":epoch giay}
    public static string TaoLenhDoiPin(string cu, string moi, string by, long ts) =>
        JsonSerializer.Serialize(new { loai = "CUA", old = cu, @new = moi, by, ts });
}
