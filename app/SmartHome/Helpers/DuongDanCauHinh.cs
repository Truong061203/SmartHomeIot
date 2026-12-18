using System.IO;
using System.Runtime.CompilerServices;

namespace SmartHome.Helpers;

// Ban Debug doc thang appsettings.json trong thu muc project (sua la ap dung, khong can build lai);
// ban Release doc file canh exe.
public static class DuongDanCauHinh
{
    public const string TenFile = "appsettings.json";

    public static string Lay()
    {
#if DEBUG
        string? project = ThuMucProject();
        if (project is not null && File.Exists(Path.Combine(project, TenFile))) return Path.Combine(project, TenFile);
#endif
        return Path.Combine(AppContext.BaseDirectory, TenFile);
    }

#if DEBUG
    // File nay nam o <project>/Helpers/, trinh bien dich ghi san duong dan luc build
    private static string? ThuMucProject([CallerFilePath] string file = "") =>
        Path.GetDirectoryName(Path.GetDirectoryName(file));
#endif
}
