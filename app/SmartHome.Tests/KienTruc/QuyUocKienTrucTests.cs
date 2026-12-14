namespace SmartHome.Tests.KienTruc;

// Quy uoc MVVM:
// - Models va Services/DieuPhoi khong dung WPF, MQTTnet, EF Core... de test doc lap.
// - ViewModels khong dung System.Windows.Controls (khong biet View cu the).
public class QuyUocKienTrucTests
{
    private static readonly string[] UsingCamChoLoi =
    {
        "using System.Windows",
        "using MQTTnet",
        "using Microsoft.EntityFrameworkCore",
        "using OpenCvSharp",
        "using Whisper",
        "using SmartHome.Views",
        "using SmartHome.ViewModels",
    };

    private static readonly string[] UsingCamChoViewModel =
    {
        "using System.Windows.Controls",
        "using SmartHome.Views",
    };

    [Theory]
    [InlineData("Models")]
    [InlineData("Services/DieuPhoi")]
    [InlineData("Services/Interfaces")]
    public void Loi_KhongDungThuVienNgoai(string thuMuc)
    {
        var viPham = TimViPham(thuMuc, UsingCamChoLoi);
        Assert.True(viPham.Count == 0, $"{thuMuc} vi pham quy uoc:\n" + string.Join("\n", viPham));
    }

    [Fact]
    public void ViewModel_KhongPhuThuocView()
    {
        var viPham = TimViPham("ViewModels", UsingCamChoViewModel);
        Assert.True(viPham.Count == 0, "ViewModels vi pham quy uoc:\n" + string.Join("\n", viPham));
    }

    private static List<string> TimViPham(string thuMuc, string[] usingCam)
    {
        string duongDan = Path.Combine(TimThuMucProject(), thuMuc);
        Assert.True(Directory.Exists(duongDan), "Khong thay thu muc " + duongDan);
        return Directory
            .EnumerateFiles(duongDan, "*.cs", SearchOption.AllDirectories)
            .SelectMany(file => File.ReadLines(file)
                .Where(dong => usingCam.Any(u => dong.TrimStart().StartsWith(u)))
                .Select(dong => $"{Path.GetFileName(file)}: {dong.Trim()}"))
            .ToList();
    }

    private static string TimThuMucProject()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SmartHome.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "SmartHome");
    }
}
