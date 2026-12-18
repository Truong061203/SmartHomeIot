using NAudio.Wave;
using SmartHome.Services.Voice;

namespace SmartHome.Tests.Voice;

public class GhiAmTests
{
    private sealed class Mic : IWaveIn
    {
        public event EventHandler<WaveInEventArgs>? DataAvailable;
        public event EventHandler<StoppedEventArgs>? RecordingStopped;
        public WaveFormat WaveFormat { get; set; } = new(16000, 16, 1);
        public int SoLanDung { get; private set; }
        public bool DaDong { get; private set; }
        public void StartRecording() { }
        public void StopRecording() => SoLanDung++;
        public void Xong() => RecordingStopped?.Invoke(this, new StoppedEventArgs());
        public void Dispose() => DaDong = true;
        public void Them(int ms, bool noi = false)
        {
            byte[] pcm = new byte[ms * 32];
            if (noi)
                for (int i = 1; i < pcm.Length; i += 2) pcm[i] = (byte)(i % 4 == 1 ? 10 : 246);
            DataAvailable?.Invoke(this, new WaveInEventArgs(pcm, pcm.Length));
        }
    }

    [Fact]
    public async Task ImLangVaTiengDongNgan_KhongGuiNhanDang()
    {
        using var dv = new GhiAmService();
        using var mic = new Mic();
        var kq = dv.GhiAsync(mic);
        mic.Them(50, true);
        mic.Them(7900);
        Assert.Equal(0, mic.SoLanDung);
        mic.Them(50);
        Assert.Equal(1, mic.SoLanDung);
        mic.Xong();
        Assert.Empty(await kq);
        Assert.True(mic.DaDong);
    }

    [Fact]
    public async Task DungSau800Ms_ChiTraMotLan()
    {
        using var dv = new GhiAmService();
        using var mic = new Mic();
        var kq = dv.GhiAsync(mic);
        mic.Them(2000);
        mic.Them(300, true);
        mic.Them(750);
        Assert.Equal(0, mic.SoLanDung);
        mic.Them(50);
        dv.Dung();
        Assert.Equal(1, mic.SoLanDung);
        Assert.False(kq.IsCompleted);
        mic.Xong();
        var mau = await kq;
        Assert.Equal(19200, mau.Length);
        Assert.NotEqual(0f, mau[3200]);
        Assert.True(mau.AsSpan(11200).IndexOfAnyExcept(0f) < 0);
    }

    [Fact]
    public async Task NoiTiepVaDungBangTay()
    {
        using var dv = new GhiAmService();
        using var mic = new Mic();
        var kq = dv.GhiAsync(mic);
        mic.Them(300, true);
        mic.Them(500);
        mic.Them(400, true);
        mic.Them(400);
        Assert.Equal(0, mic.SoLanDung);
        dv.Dung();
        mic.Xong();
        Assert.Equal(22400, (await kq).Length);
    }
}
