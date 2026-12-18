using System.IO;
using Microsoft.Extensions.Configuration;

namespace SmartHome.Helpers;

public static class ThuMucDuLieu
{
    // "DuLieu:ThuMucGoc" trong appsettings.json; duong dan tuong doi tinh tu thu muc exe
    public static string Lay(IConfiguration cauHinh)
    {
        // Gia tri rong hoac sai thi dung "data" (DocCauHinh da ghi canh bao)
        string? thuMuc = cauHinh["DuLieu:ThuMucGoc"]?.Trim();
        if (string.IsNullOrEmpty(thuMuc) || thuMuc.IndexOfAny(Path.GetInvalidPathChars()) >= 0) thuMuc = "data";
        return Path.IsPathRooted(thuMuc) ? thuMuc : Path.Combine(AppContext.BaseDirectory, thuMuc);
    }
}
