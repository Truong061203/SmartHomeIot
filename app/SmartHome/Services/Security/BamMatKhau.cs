using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace SmartHome.Services.Security;

// Bam mat khau PBKDF2-SHA256, luu dang pbkdf2$<vong>$<salt b64>$<hash b64>
public static class BamMatKhau
{
    private const int SoVong = 100_000;
    private const int DoDaiSalt = 16;
    private const int DoDaiHash = 32;
    private static readonly HashAlgorithmName ThuatToan = HashAlgorithmName.SHA256;

    public static string Bam(string matKhau)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(DoDaiSalt);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(matKhau), salt, SoVong, ThuatToan, DoDaiHash);
        return string.Join('$', "pbkdf2", SoVong.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    // Chuoi bam hong thi tra false, khong nem
    public static bool Dung(string matKhau, string chuoiBam)
    {
        string[] phan = chuoiBam.Split('$');
        if (phan.Length != 4 || phan[0] != "pbkdf2") return false;
        if (!int.TryParse(phan[1], NumberStyles.None, CultureInfo.InvariantCulture, out int soVong) || soVong <= 0)
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(phan[2]);
            byte[] hashLuu = Convert.FromBase64String(phan[3]);
            byte[] hashNhap = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(matKhau), salt, soVong, ThuatToan, hashLuu.Length);
            return CryptographicOperations.FixedTimeEquals(hashNhap, hashLuu);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
