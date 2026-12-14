using Serilog.Core;
using Serilog.Events;

namespace SmartHome.Helpers;

/// <summary>Dem so dong Warning va Error/Critical trong 1 lan chay, de ghi vao khung ket thuc.</summary>
public sealed class DemLoiCanhBaoSink : ILogEventSink
{
    private int _soCanhBao;
    private int _soLoi;

    public int SoCanhBao => _soCanhBao;

    public int SoLoi => _soLoi;

    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        if (logEvent.Level == LogEventLevel.Warning)
        {
            Interlocked.Increment(ref _soCanhBao);
        }
        else if (logEvent.Level is LogEventLevel.Error or LogEventLevel.Fatal)
        {
            Interlocked.Increment(ref _soLoi);
        }
    }
}
