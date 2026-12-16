using System.IO;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Services.Interfaces;
using Whisper.net;

namespace SmartHome.Services.Voice;

// Chuyen am thanh thanh chu bang Whisper.net (offline). Nap model 1 lan (nang), dung lai cho
// moi lan ghi am. Dang ky Singleton.
public sealed class NhanDangGiongNoiService : INhanDangGiongNoiService, IAsyncDisposable
{
    private readonly ILogger<NhanDangGiongNoiService> _logger;
    private readonly object _khoaNap = new();
    private WhisperFactory? _factory;
    private bool _daThuNap;

    public NhanDangGiongNoiService(ILogger<NhanDangGiongNoiService> logger)
    {
        _logger = logger;
    }

    public bool CoModel => File.Exists(DuongDanModelGiongNoi.DuongDanModel);

    public async Task<string?> ChuyenThanhChuAsync(float[] mauThanh, CancellationToken ct = default)
    {
        if (mauThanh.Length == 0) return null;

        var factory = NapModelNeuChua();
        if (factory is null) return null;

        using var processor = factory.CreateBuilder().WithLanguage("vi").Build();

        var cauTra = new System.Text.StringBuilder();
        await foreach (var doan in processor.ProcessAsync(mauThanh, ct))
        {
            cauTra.Append(doan.Text);
        }

        string ketQua = cauTra.ToString().Trim();
        return ketQua.Length == 0 ? null : ketQua;
    }

    // Nap WhisperFactory 1 lan duy nhat (nang, vai giay); loi hoac thieu model thi tra null,
    // khong nem ra ngoai (viec binh thuong theo app/CLAUDE.md §7).
    private WhisperFactory? NapModelNeuChua()
    {
        lock (_khoaNap)
        {
            if (_daThuNap) return _factory;
            _daThuNap = true;

            if (!CoModel)
            {
                _logger.LogWarning("Khong thay model Whisper tai {DuongDan}, xem docs/huong-dan-whisper.md",
                    DuongDanModelGiongNoi.DuongDanModel);
                return null;
            }

            try
            {
                _factory = WhisperFactory.FromPath(DuongDanModelGiongNoi.DuongDanModel);
                _logger.LogInformation("Da nap model nhan dang giong noi {Model}", "ggml-base.bin");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Khong nap duoc model Whisper");
                _factory = null;
            }

            return _factory;
        }
    }

    public ValueTask DisposeAsync()
    {
        _factory?.Dispose();
        return ValueTask.CompletedTask;
    }
}
