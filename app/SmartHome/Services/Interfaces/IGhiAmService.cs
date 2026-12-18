namespace SmartHome.Services.Interfaces;

public interface IGhiAmService
{
    bool CoMicro { get; }
    event EventHandler<float>? MucAmThanhDoi;

    // Một phiên duy nhất, hoàn tất khi dừng bằng tay, hết lời hoặc đủ 8 giây.
    Task<float[]> GhiAsync();
    void Dung();
}
