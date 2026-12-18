using Microsoft.Extensions.Logging;
using NAudio.Wave;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.AnNinh;

// Tu tao tieng bip bang NAudio, khong can file am thanh
public sealed class AmBaoService(ILogger<AmBaoService> logger) : IAmBaoService, IDisposable
{
    private readonly object _khoa = new();
    private WaveOutEvent? _loa;
    private bool _dangLap;

    public void KeuLap() => Phat(lap: true);

    public void KeuMotLan() => Phat(lap: false);

    public void Tat()
    {
        lock (_khoa)
        {
            _loa?.Dispose();
            _loa = null;
            _dangLap = false;
        }
    }

    public void Dispose() => Tat();

    private void Phat(bool lap)
    {
        lock (_khoa)
        {
            if (_dangLap) return;
            Tat();
            try
            {
                _loa = new WaveOutEvent { DesiredLatency = 200 };
                _loa.Init(new TiengBip(lap ? null : 3));
                _loa.Play();
                _dangLap = lap;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Không phát được âm báo, cảnh báo chỉ hiện bằng chữ");
                Tat();
            }
        }
    }

    // Bip 0,3 s, nghi 0,3 s. soBip null: keu mai.
    private sealed class TiengBip(int? soBip) : ISampleProvider
    {
        private const int TanSoMau = 44100;
        private const int MotNhip = TanSoMau * 6 / 10;
        private const int PhanKeu = TanSoMau * 3 / 10;
        private const double TanSo = 1000;
        private const float BienDo = 0.35f;
        private int _viTri;
        private int _daKeu;

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(TanSoMau, 1);

        public int Read(float[] buffer, int offset, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_daKeu >= soBip) return i;
                buffer[offset + i] = _viTri < PhanKeu
                    ? BienDo * (float)Math.Sin(2 * Math.PI * TanSo * _viTri / TanSoMau)
                    : 0;
                if (++_viTri < MotNhip) continue;
                _viTri = 0;
                if (soBip is not null) _daKeu++;
            }
            return count;
        }
    }
}
