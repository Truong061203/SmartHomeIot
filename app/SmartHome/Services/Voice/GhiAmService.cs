using NAudio.Wave;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Voice;

public sealed class GhiAmService : IGhiAmService, IDisposable
{
    private readonly object _khoa = new();
    private Action? _dung;
    private bool _dangDung;

    public bool CoMicro => WaveInEvent.DeviceCount > 0;
    public event EventHandler<float>? MucAmThanhDoi;

    public Task<float[]> GhiAsync() =>
        GhiAsync(new WaveInEvent { WaveFormat = new WaveFormat(16000, 16, 1), BufferMilliseconds = 50 });

    internal async Task<float[]> GhiAsync(IWaveIn mic)
    {
        using var thietBi = mic;
        var ketQua = new TaskCompletionSource<float[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var loc = new BoLocGiongNoi();

        void KhiCoDuLieu(object? sender, WaveInEventArgs e)
        {
            loc.Them(e.Buffer.AsSpan(0, e.BytesRecorded));
            MucAmThanhDoi?.Invoke(this, loc.Muc);
            if (loc.NenDung) Dung();
        }

        void KhiDung(object? sender, StoppedEventArgs e)
        {
            if (e.Exception != null) ketQua.TrySetException(e.Exception);
            else ketQua.TrySetResult(loc.LayMau());
        }

        lock (_khoa)
        {
            if (_dung != null) throw new InvalidOperationException("Micro đang bận");
            _dangDung = false;
            _dung = () =>
            {
                try { mic.StopRecording(); }
                catch (Exception ex) { ketQua.TrySetException(ex); }
            };
        }
        try
        {
            mic.DataAvailable += KhiCoDuLieu;
            mic.RecordingStopped += KhiDung;
            mic.StartRecording();
            return await ketQua.Task.ConfigureAwait(false);
        }
        finally
        {
            mic.DataAvailable -= KhiCoDuLieu;
            mic.RecordingStopped -= KhiDung;
            lock (_khoa) _dung = null;
        }
    }

    public void Dung()
    {
        lock (_khoa)
        {
            if (_dung == null || _dangDung) return;
            _dangDung = true;
            _dung();
        }
    }

    public void Dispose() => Dung();
}
