using System.Text.RegularExpressions;

namespace SmartHome.Helpers;

/// <summary>
/// Thay gia tri PIN/mat khau/token trong chuoi bang "***", giu nguyen phan con lai.
/// Vi du payload doi PIN <c>{"old":"..","new":".."}</c> thanh <c>{"old":"***","new":"***"}</c>.
/// La lop chan cuoi: van khong duoc co y ghi bi mat vao log.
/// </summary>
public static partial class CheBiMatLog
{
    public const string ThayThe = "***";

    // Khoa nhay cam roi ":" hoac "=", chap nhan co/khong dau nhay. Gia tri dung o nhay, phay, khoang trang, }, ;, &.
    [GeneratedRegex(
        """(?<khoa>["']?\b(?:pin|pin_user|pin_admin|old|new|pass|password|pwd|mat_?khau|token|secret|api_?key)\b["']?\s*[:=]\s*)(?<nhay>["']?)[^"',\s}&;]+""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex GiaTriNhayCam();

    // Ten thuoc tinh log ma ca gia tri la bi mat, vi du {Pin}, {MatKhau}.
    [GeneratedRegex(
        "^(?:pin|pin_?cu|pin_?moi|old|new|password|mat_?khau(?:_?moi|_?cu)?|token|secret|api_?key)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex TenNhayCam();

    public static bool LaTenNhayCam(string ten) => TenNhayCam().IsMatch(ten);

    public static string Che(string? vanBan)
    {
        if (string.IsNullOrEmpty(vanBan))
        {
            return vanBan ?? string.Empty;
        }

        try
        {
            return GiaTriNhayCam().Replace(vanBan, m => m.Groups["khoa"].Value + m.Groups["nhay"].Value + ThayThe);
        }
        catch (RegexMatchTimeoutException)
        {
            // Chuoi bat thuong: bo ca chuoi cho an toan.
            return ThayThe;
        }
    }
}
