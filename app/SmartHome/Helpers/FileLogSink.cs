using System.IO;
using System.Text;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;

namespace SmartHome.Helpers;

/// <summary>
/// Ghi thang dong log da dinh dang vao mot file co san duong dan (ten file da co ngay dang yyyy-MM-dd,
/// tinh truoc luc khoi dong nen khong dung RollingInterval cua Serilog.Sinks.File).
/// Khi truyen <paramref name="khungMo"/>, lan Emit dau tien se ghi khung mo truoc dong log,
/// de file loi- chi xuat hien (kem khung) dung luc co dong Warning/Error dau tien trong ngay.
/// </summary>
public sealed class FileLogSink(string duongDan, ITextFormatter dinhDang, Func<string>? khungMo = null) : ILogEventSink
{
    private static readonly UTF8Encoding MaHoa = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _duongDan = duongDan ?? throw new ArgumentNullException(nameof(duongDan));
    private readonly ITextFormatter _dinhDang = dinhDang ?? throw new ArgumentNullException(nameof(dinhDang));
    private readonly Lock _khoa = new();
    private bool _daGhiKhung;

    public bool DaGhiKhung
    {
        get { lock (_khoa) { return _daGhiKhung; } }
    }

    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        lock (_khoa)
        {
            try
            {
                using var ghi = new StreamWriter(new FileStream(_duongDan, FileMode.Append, FileAccess.Write, FileShare.Read), MaHoa);
                if (khungMo != null && !_daGhiKhung)
                {
                    ghi.Write(khungMo());
                    _daGhiKhung = true;
                }
                _dinhDang.Format(logEvent, ghi);
            }
            catch (IOException)
            {
                // Khong ghi duoc file log (dia day, bi khoa...) thi bo qua dong nay,
                // khong duoc lam sap ca app chi vi ly do ghi log.
            }
            catch (UnauthorizedAccessException)
            {
                // Nhu tren.
            }
        }
    }
}
