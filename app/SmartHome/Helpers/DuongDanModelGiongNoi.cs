using System.IO;

namespace SmartHome.Helpers;

// Model Whisper (ggml-small-q5_1.bin) duoc chep canh exe khi build (models/whisper), khong dua len git.
// Cach tai: xem docs/huong-dan-whisper.md.
public static class DuongDanModelGiongNoi
{
    public static string ThuMuc => Path.Combine(AppContext.BaseDirectory, "models", "whisper");

    public static string DuongDanModel => Path.Combine(ThuMuc, "ggml-small-q5_1.bin");
}
