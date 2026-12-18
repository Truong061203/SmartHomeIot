namespace SmartHome.Services.Interfaces;

// Chuyen mau am thanh (16kHz mono, -1..1) thanh chu chay offline tren may.
public interface INhanDangGiongNoiService
{
    // Chuẩn bị bộ nhận dạng ở nền, không chuyển kết quả sang điều khiển.
    Task LamNongAsync();

    bool CoModel { get; }

    // null khi khong nghe ro cau nao (im lang, qua ngan)
    Task<string?> ChuyenThanhChuAsync(float[] mauThanh, CancellationToken ct = default);
}
