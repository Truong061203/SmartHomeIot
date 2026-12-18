using System.IO;
using Microsoft.Extensions.Logging;
using NAudio.Wave;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Voice;

// Chỉ phát WAV đóng gói cùng app. Không gọi mạng hoặc chạy tiến trình TTS.
public sealed class LoaService(ILogger<LoaService> logger) : ILoaService
{
    private static readonly WaveFormat DinhDang = new(24000, 16, 1);

    internal static MemoryStream Ghep(IReadOnlyList<string> cacDoan)
    {
        using var dem = new MemoryStream();
        foreach (var ten in cacDoan)
        {
            if (string.IsNullOrEmpty(ten) || ten.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
                throw new InvalidDataException("Tên đoạn đọc không hợp lệ");
            var duongDan = Path.Combine(AppContext.BaseDirectory, "Resources", "Audio", "HoaiMy", ten + ".wav");
            using var wav = new WaveFileReader(duongDan);
            if (!DinhDang.Equals(wav.WaveFormat) || wav.Length == 0 || wav.TotalTime.TotalSeconds > 12)
                throw new InvalidDataException($"Sai định dạng WAV {ten}");
            wav.CopyTo(dem);
        }
        return new MemoryStream(dem.ToArray(), writable: false);
    }

    public async Task PhatAsync(IReadOnlyList<string> cacDoan, CancellationToken ct)
    {
        if (cacDoan.Count == 0 || ct.IsCancellationRequested) return;
        try
        {
            await Task.Run(async () =>
            {
                using var duLieu = Ghep(cacDoan);
                using var am = new RawSourceWaveStream(duLieu, DinhDang);
                using var loa = new WaveOutEvent { DesiredLatency = 100 };
                var xong = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                loa.PlaybackStopped += (_, e) =>
                {
                    if (e.Exception != null) xong.TrySetException(e.Exception);
                    else xong.TrySetResult();
                };
                loa.Init(am);
                ct.ThrowIfCancellationRequested();
                loa.Play();
                await xong.Task.WaitAsync(am.TotalTime + TimeSpan.FromSeconds(2), ct);
            }, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không phát được âm thanh Hoài My, giữ lại phản hồi bằng chữ");
        }
    }
}
