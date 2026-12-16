namespace SmartHome.Services.Interfaces;

// Chuyen mau am thanh (16kHz mono, -1..1) thanh chu bang Whisper.net, chay offline tren may.
public interface INhanDangGiongNoiService
{
    // false khi chua tai model (xem docs/huong-dan-whisper.md) hoac thieu file model
    bool CoModel { get; }

    // null khi khong nghe ro cau nao (im lang, qua ngan)
    Task<string?> ChuyenThanhChuAsync(float[] mauThanh, CancellationToken ct = default);
}
