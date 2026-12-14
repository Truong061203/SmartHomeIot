using System.IO;

namespace SmartHome.Helpers;

// Model nhan dien duoc chep canh exe khi build (models/buffalo_s). Thieu thi tat nhan dien, app van chay.
public static class KiemTraModel
{
    public static readonly string[] CacFile = ["det_500m.onnx", "w600k_mbf.onnx"];

    public static string ThuMuc => Path.Combine(AppContext.BaseDirectory, "models", "buffalo_s");

    public static IReadOnlyList<string> TimFileThieu() =>
        CacFile.Where(f => !File.Exists(Path.Combine(ThuMuc, f))).ToList();
}
