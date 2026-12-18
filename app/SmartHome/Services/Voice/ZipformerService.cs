using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.ML.OnnxRuntime;
using SherpaOnnx;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Voice;

// Zipformer-vi int8 2025-04-20. Khóa chung cho nạp, suy luận và giải phóng tài nguyên native.
public sealed class ZipformerService : INhanDangGiongNoiService, IAsyncDisposable
{
    private const string Encoder = "encoder-epoch-12-avg-8.int8.onnx";
    private const string Decoder = "decoder-epoch-12-avg-8.onnx";
    private const string Joiner = "joiner-epoch-12-avg-8.int8.onnx";
    private const string Tokens = "tokens.txt";

    // Từ chối file sai phiên bản hoặc tải dở trước khi chuyển đường dẫn cho thư viện native.
    private static readonly Dictionary<string, string> MaTep = new()
    {
        [Encoder] = "B3ABDEF7A660FEA7FAF5E076B3C7613B0FC98406707103784D018189BB522124",
        [Decoder] = "D1D27CCA84C824A8ACF5CE6EDF0F2C0880CFE295D2E69B95134DE1707E1D9998",
        [Joiner] = "38EC49E1C18E4FEB0CAD4DE13E25C83A866CF56F4A66F22E8FF579D591A69A46",
        [Tokens] = "F536D03C2E95EBD2930CF0ABEC88E823BD17D3C1933DA7AE6A82DB3B80605E15",
    };

    private readonly ILogger<ZipformerService> _logger;
    private readonly string _thuMuc;
    private readonly SemaphoreSlim _khoa = new(1, 1);
    private readonly CancellationTokenSource _dong = new();
    private int _daDispose;
    private OfflineRecognizer? _model;

    public ZipformerService(ILogger<ZipformerService> logger)
        : this(logger, Path.Combine(AppContext.BaseDirectory, "models", "zipformer-vi-2025")) { }

    internal ZipformerService(ILogger<ZipformerService> logger, string thuMuc)
    {
        _logger = logger;
        _thuMuc = thuMuc;
    }

    private string Tep(string ten) => Path.Combine(_thuMuc, ten);
    private bool DuTep => MaTep.Keys.All(ten => File.Exists(Tep(ten)));
    public bool CoModel => _model != null || DuTep;

    public async Task LamNongAsync()
    {
        try
        {
            // Chỉ khởi tạo model, không chuyển văn bản vào luồng điều khiển.
            await XuLyAsync(null, _dong.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _logger.LogWarning(ex, "Không nạp được model giọng nói"); }
    }

    public Task<string?> ChuyenThanhChuAsync(float[] mauThanh, CancellationToken ct = default) =>
        mauThanh.Length == 0 ? Task.FromResult<string?>(null) : XuLyAsync(mauThanh, ct);

    private async Task<string?> XuLyAsync(float[]? mau, CancellationToken ct)
    {
        using var huy = CancellationTokenSource.CreateLinkedTokenSource(ct, _dong.Token);
        var token = huy.Token;
        await _khoa.WaitAsync(token).ConfigureAwait(false);
        try
        {
            try
            {
                var chu = await Task.Run(() => NhanDang(mau, token), token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                return chu;
            }
            catch (Exception ex) when (ex is not OperationCanceledException && !token.IsCancellationRequested)
            {
                // Bỏ model hỏng để lần sau nạp lại; lỗi được báo lên màn hình ở chỗ gọi.
                _model?.Dispose();
                _model = null;
                _logger.LogError(ex, "Zipformer nhận dạng thất bại");
                throw;
            }
        }
        finally { _khoa.Release(); }
    }

    private string? NhanDang(float[]? mau, CancellationToken ct)
    {
        _model ??= Nap();
        ct.ThrowIfCancellationRequested();
        if (mau == null) return null;
        var gio = Stopwatch.StartNew();
        using var luong = _model.CreateStream();
        luong.AcceptWaveform(16000, mau);
        // Decode đồng bộ. Khi hủy, đợi native trả về rồi bỏ kết quả trước khi nhả khóa.
        _model.Decode(luong);
        ct.ThrowIfCancellationRequested();
        var chu = LocVanBan(luong.Result.Text);
        _logger.LogInformation("Zipformer CPU 2 luồng, {Mau} mẫu, nhận dạng {Ms} ms", mau.Length, gio.ElapsedMilliseconds);
        return chu;
    }

    internal static string? LocVanBan(string? cau)
    {
        var chu = cau?.Trim().ToLowerInvariant();
        return string.IsNullOrWhiteSpace(chu) || chu is "ừ" or "ờ" || !chu.Any(char.IsLetterOrDigit) ? null : chu;
    }

    private OfflineRecognizer Nap()
    {
        var gio = Stopwatch.StartNew();
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64)
            throw new PlatformNotSupportedException("Zipformer yêu cầu Windows x64");
        if (!DuTep) throw new FileNotFoundException("Thiếu model trong models/zipformer-vi-2025");
        foreach (var (ten, ma) in MaTep)
        {
            using var tep = File.OpenRead(Tep(ten));
            if (Convert.ToHexString(SHA256.HashData(tep)) != ma)
                throw new InvalidDataException($"Sai SHA256 của {ten}");
        }

        // Nạp cùng ONNX Runtime 1.32 của hai service khuôn mặt trước khi gọi Sherpa.
        _ = OrtEnv.Instance();
        var cauHinh = new OfflineRecognizerConfig();
        cauHinh.ModelConfig.Transducer.Encoder = Tep(Encoder);
        cauHinh.ModelConfig.Transducer.Decoder = Tep(Decoder);
        cauHinh.ModelConfig.Transducer.Joiner = Tep(Joiner);
        cauHinh.ModelConfig.Tokens = Tep(Tokens);
        cauHinh.ModelConfig.NumThreads = 2;
        cauHinh.ModelConfig.Provider = "cpu";
        cauHinh.DecodingMethod = "greedy_search";
        var model = new OfflineRecognizer(cauHinh);
        _logger.LogInformation("Nạp Zipformer-vi int8 2025 trên CPU trong {Ms} ms", gio.ElapsedMilliseconds);
        return model;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _daDispose, 1) == 1) return;
        await _dong.CancelAsync().ConfigureAwait(false);
        await _khoa.WaitAsync().ConfigureAwait(false);
        _model?.Dispose();
        _dong.Dispose();
        _khoa.Dispose();
    }
}
