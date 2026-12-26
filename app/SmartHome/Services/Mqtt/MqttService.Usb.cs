using Microsoft.Extensions.Logging;
using SmartHome.Models;
using SmartHome.Services.Usb;

namespace SmartHome.Services.Mqtt;

public sealed partial class MqttService
{
    private readonly UsbEspService? _usb;
    private Task? _theoDoi;
    private int _dangCho;
    private int _loiDoc;
    private volatile AnhUsb? _anh;
    private readonly object _giaoDich = new();
    private AnhUsb? Anh => Esp32Online ? null : _anh;
    public bool QuaUsb => Anh != null;

    private async Task TheoDoiUsbAsync(CancellationToken ct)
    {
        try
        {
            // Give the broker one telemetry interval before opening any serial port.
            await Task.Delay(1800, ct);
            while (!ct.IsCancellationRequested)
            {
                lock (_giaoDich)
                {
                    if (Esp32Online)
                    {
                        // Man Ket noi dang dung cong thi de no tu dong khi xong
                        if (!_usb!.DangCauHinh) _usb.DongCong();
                        _anh = null;
                        _loiDoc = 0;
                    }
                    else if (Volatile.Read(ref _dangCho) == 0) CapNhatUsb(null, false, ct);
                }
                await Task.Delay(Esp32Online || _loiDoc > 0 ? 300 : QuaUsb ? 1200 : 1500, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        finally { _usb!.DongCong(); }
    }

    private AnhUsb? CapNhatUsb(ThietBi? tb, bool bat, CancellationToken ct)
    {
        AnhUsb? tin;
        try { tin = _usb!.DocUsb(tb, bat, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            tin = null;
            _usb!.DongCong();
            _logger.LogWarning(ex, "Lỗi đường truyền USB");
        }
        NhanUsb(tin);
        return tin;
    }

    internal void NhanUsb(AnhUsb? tin)
    {
        bool cu = QuaUsb;
        if (cu && tin == null && ++_loiDoc < 3) return;
        _loiDoc = 0;
        _anh = Esp32Online ? null : tin;
        if (cu != QuaUsb) _logger.LogInformation("Dự phòng USB hoạt động: {Usb}", QuaUsb);
        if (cu || QuaUsb) TrangThaiDoi?.Invoke(this, EventArgs.Empty);
    }

    public Task<bool> GuiUsbAsync(ThietBi tb, bool bat, CancellationToken ct) => Task.Run(() =>
    {
        Interlocked.Increment(ref _dangCho);
        try
        {
            lock (_giaoDich)
            {
                if (!QuaUsb || _huy.IsCancellationRequested || AnhUsb.MaThietBi(tb) == null) return false;
                ct.ThrowIfCancellationRequested();
                var tin = CapNhatUsb(tb, bat, _huy.Token);
                return tin?.Doc(tb) == bat;
            }
        }
        finally { Interlocked.Decrement(ref _dangCho); }
    }, ct);
}
