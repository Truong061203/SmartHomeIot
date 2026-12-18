using System.IO;
using System.Text.Json;
using SmartHome.Models;

namespace SmartHome.Services.Voice;

internal static class TuDien
{
    internal static readonly Dictionary<string, CamBienHoi> CamBien = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, string> HanhDong = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, string> ViTri = new(StringComparer.Ordinal);
    internal static readonly HashSet<string> ChuaHoTro = new(StringComparer.Ordinal);
    internal static readonly HashSet<string> NgheGiongQuat = new(StringComparer.Ordinal);

    static TuDien()
    {
        using var tep = typeof(TuDien).Assembly.GetManifestResourceStream("TuDienGiongNoi.json")
            ?? throw new InvalidDataException("Thiếu từ điển giọng nói.");
        using var json = JsonDocument.Parse(tep);
        var goc = json.RootElement;
        foreach (var (ten, cum) in Doc(goc, "CamBien"))
            CamBien.Add($" {cum} ", Enum.Parse<CamBienHoi>(ten));
        foreach (var (ten, cum) in Doc(goc, "HanhDong"))
        {
            if (ten is not ("bật" or "tắt" or "mở") || cum.Contains(' ') ||
                cum is "đừng" or "không" or "hủy" or "thôi" or "chưa" or "tất")
                throw new InvalidDataException($"Biến thể hành động không hợp lệ: {cum}");
            HanhDong.Add(cum, ten);
        }
        foreach (var (ten, cum) in Doc(goc, "ViTri"))
        {
            if (ten is not ("phòng khách" or "phòng ngủ" or "hành lang") || cum.Split(' ').Length != 2)
                throw new InvalidDataException($"Vị trí không hợp lệ: {cum}");
            ViTri.Add(cum, ten);
        }
        foreach (var ten in goc.GetProperty("ChuaHoTro").EnumerateArray())
            ChuaHoTro.Add(ten.GetString()!);
        foreach (var cum in goc.GetProperty("NgheGiongQuat").EnumerateArray())
            NgheGiongQuat.Add(TrichXuatThucThe.ChuanHoa(cum.GetString()!));
    }

    private static IEnumerable<(string, string)> Doc(JsonElement goc, string nhom)
    {
        foreach (var muc in goc.GetProperty(nhom).EnumerateObject())
        foreach (var tu in muc.Value.EnumerateArray())
        {
            var cum = TrichXuatThucThe.ChuanHoa(tu.GetString()!);
            if (cum.Length == 0) throw new InvalidDataException($"Từ khóa trống ở {nhom}");
            yield return (muc.Name, cum);
        }
    }
}
