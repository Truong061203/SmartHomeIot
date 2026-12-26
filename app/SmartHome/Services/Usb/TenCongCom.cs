using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SmartHome.Services.Usb;

// Doc ten than thien cua cong COM tu registry Windows (khong can System.Management).
// Vd COM4 -> "Silicon Labs CP210x USB to UART Bridge", COM5 -> "Standard Serial over Bluetooth link"
internal static partial class TenCongCom
{
    private static readonly (string Nhanh, bool QuaUsb)[] Nhanh =
        [("USB", true), ("FTDIBUS", true), ("BTHENUM", false)];

    // Co the nem SecurityException/UnauthorizedAccessException/IOException: noi goi tu bat
    public static Dictionary<string, (string MoTa, bool QuaUsb)> Doc()
    {
        var ketQua = new Dictionary<string, (string, bool)>(StringComparer.OrdinalIgnoreCase);
        foreach (var (nhanh, quaUsb) in Nhanh)
        {
            using var goc = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + nhanh);
            if (goc is null) continue;
            foreach (var thietBi in goc.GetSubKeyNames())
            {
                using var tb = goc.OpenSubKey(thietBi);
                if (tb is null) continue;
                foreach (var ban in tb.GetSubKeyNames()) DocMot(tb, ban, quaUsb, ketQua);
            }
        }
        return ketQua;
    }

    private static void DocMot(RegistryKey tb, string ban, bool quaUsb, Dictionary<string, (string, bool)> ketQua)
    {
        using var k = tb.OpenSubKey(ban);
        using var cfg = k?.OpenSubKey("Device Parameters");
        if (k is null || cfg?.GetValue("PortName") is not string cong || !cong.StartsWith("COM", StringComparison.OrdinalIgnoreCase)) return;
        string moTa = k.GetValue("FriendlyName") as string ?? "";
        // Bo hau to "(COM4)" va ten hang dau dong cho gon o chon cong
        moTa = HauToCong().Replace(moTa, "").Trim();
        moTa = TenHang().Replace(moTa, "");
        ketQua.TryAdd(cong, (moTa.Length > 0 ? moTa : "Cổng nối tiếp", quaUsb));
    }

    [GeneratedRegex(@"\s*\(COM\d+\)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex HauToCong();

    [GeneratedRegex(@"^(Silicon Labs|Prolific|FTDI|WCH|Microsoft)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex TenHang();
}
