using NAudio.Wave;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Voice;

// Ghi am 16kHz mono bang NAudio (WaveInEvent). Dang ky Singleton, khong giu thiet bi
// giua cac lan ghi (chi mo WaveInEvent luc BatDau, dong luc DungLaiAsync).
public sealed class GhiAmService : IGhiAmService, IDisposable
{
    private const int TanSo = 16000;
    private const int GiayToiDa = 8;

    private readonly object _khoa = new();
    private readonly List<byte> _dem = [];
    private WaveInEvent? _waveIn;

    public bool CoMicro => WaveInEvent.DeviceCount > 0;
    public bool DangGhi { get; private set; }

    public event EventHandler<float>? MucAmThanhDoi;
    public event EventHandler<float[]>? TuDongDung;

    public void BatDau()
    {
        if (DangGhi || !CoMicro) return;

        lock (_khoa) _dem.Clear();
        _waveIn = new WaveInEvent { WaveFormat = new WaveFormat(TanSo, 16, 1), BufferMilliseconds = 100 };
        _waveIn.DataAvailable += KhiCoDuLieu;
        _waveIn.StartRecording();
        DangGhi = true;
    }

    public Task<float[]> DungLaiAsync()
    {
        if (!DangGhi) return Task.FromResult(Array.Empty<float>());

        _waveIn!.StopRecording();
        return Task.FromResult(DongVaLayMau());
    }

    private void KhiCoDuLieu(object? sender, WaveInEventArgs e)
    {
        lock (_khoa) _dem.AddRange(e.Buffer.AsSpan(0, e.BytesRecorded).ToArray());

        MucAmThanhDoi?.Invoke(this, TinhMucAmThanh(e.Buffer, e.BytesRecorded));

        if (_dem.Count >= TanSo * 2 * GiayToiDa)
        {
            _waveIn?.StopRecording();
            TuDongDung?.Invoke(this, DongVaLayMau());
        }
    }

    // RMS chuan hoa 0..1, de ve thanh song (khong can chinh xac tuyet doi)
    private static float TinhMucAmThanh(byte[] buffer, int soByte)
    {
        if (soByte < 2) return 0f;
        long tongBinhPhuong = 0;
        int soMau = soByte / 2;
        for (int i = 0; i < soMau; i++)
        {
            short mau = BitConverter.ToInt16(buffer, i * 2);
            tongBinhPhuong += (long)mau * mau;
        }
        double rms = Math.Sqrt(tongBinhPhuong / (double)soMau);
        return (float)Math.Clamp(rms / short.MaxValue * 4, 0, 1);
    }

    private float[] DongVaLayMau()
    {
        _waveIn?.Dispose();
        _waveIn = null;
        DangGhi = false;

        byte[] bytes;
        lock (_khoa) bytes = _dem.ToArray();

        var mau = new float[bytes.Length / 2];
        for (int i = 0; i < mau.Length; i++) mau[i] = BitConverter.ToInt16(bytes, i * 2) / (float)short.MaxValue;
        return mau;
    }

    public void Dispose()
    {
        _waveIn?.Dispose();
    }
}
