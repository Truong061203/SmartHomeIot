using System.Security.Cryptography;
using System.Text;

namespace SmartHome.Services.Security;

// Token ma hoa DPAPI (theo tai khoan Windows dang chay app) roi doi sang base64 de ghi vao settings.json
public static class MaHoaToken
{
    public static string Ma(string token) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(token), null, DataProtectionScope.CurrentUser));

    // null khi rong hoac khong giai duoc (doi may, doi tai khoan Windows, file sua tay)
    public static string? Giai(string? maHoa)
    {
        if (string.IsNullOrWhiteSpace(maHoa)) return null;
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(maHoa), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }
}
