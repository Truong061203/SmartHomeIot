using System.IO;
using Microsoft.Extensions.Configuration;

namespace SmartHome.Helpers;

public static class ThuMucDuLieu
{
    // "DuLieu:ThuMucGoc" trong appsettings.json; duong dan tuong doi tinh tu thu muc exe
    public static string Lay(IConfiguration cauHinh)
    {
        string thuMuc = cauHinh["DuLieu:ThuMucGoc"] ?? "data";
        return Path.IsPathRooted(thuMuc) ? thuMuc : Path.Combine(AppContext.BaseDirectory, thuMuc);
    }
}
