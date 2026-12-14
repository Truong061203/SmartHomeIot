using Microsoft.Extensions.Logging;
using SmartHome.Models;

namespace SmartHome.Services.Vision;

// O chua khung moi nhat + thread giao rieng: thread doc camera chi bo khung vao roi doc tiep,
// ben nhan (nhan dien) cham thi khung cu bi thay bang khung moi, khong xep hang.
internal sealed class KhungMoiNhat : IDisposable
{
    private static readonly TimeSpan ChoThreadDung = TimeSpan.FromSeconds(2);

    private readonly Action<KhungHinh> _giao;
    private readonly ILogger _logger;
    private readonly object _khoa = new();
    private readonly AutoResetEvent _coKhung = new(false);
    private readonly CancellationTokenSource _huy = new();
    private readonly Thread _thread;
    private KhungHinh? _khung;

    public KhungMoiNhat(Action<KhungHinh> giao, ILogger logger)
    {
        _giao = giao;
        _logger = logger;
        _thread = new Thread(VongGiao) { IsBackground = true, Name = "Giao khung nhan dien" };
        _thread.Start();
    }

    public void Dat(KhungHinh khung)
    {
        lock (_khoa)
        {
            _khung = khung;
        }
        _coKhung.Set();
    }

    private void VongGiao()
    {
        var cho = new[] { _huy.Token.WaitHandle, _coKhung };
        while (WaitHandle.WaitAny(cho) == 1)
        {
            KhungHinh? khung;
            lock (_khoa)
            {
                khung = _khung;
                _khung = null;
            }
            if (khung is null) continue;

            try
            {
                _giao(khung);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Xử lý khung nhận diện lỗi, bỏ khung này và chờ khung sau");
            }
        }
    }

    public void Dispose()
    {
        _huy.Cancel();
        // Ben nhan con dang xu ly lau thi de thread nen tu thoat, khong giai phong handle no dang cho
        if (!_thread.Join(ChoThreadDung)) return;
        _huy.Dispose();
        _coKhung.Dispose();
    }
}
