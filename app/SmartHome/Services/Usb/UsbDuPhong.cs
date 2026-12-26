using System.IO;
using System.IO.Ports;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using SmartHome.Models;
using SmartHome.Services.Mqtt;

namespace SmartHome.Services.Usb;

internal sealed record AnhUsb(int Ma, MoiTruong MoiTruong, bool Khoa, bool PK, bool PN, bool HL, bool Quat)
{
    public bool? Doc(ThietBi tb) => tb switch
    {
        ThietBi.DenPhongKhach => PK, ThietBi.DenPhongNgu => PN,
        ThietBi.DenHanhLang => HL, ThietBi.Quat => Quat, _ => null
    };

    public static AnhUsb? Parse(string? line)
    {
        if (line == null || MqttPayload.DocMoiTruong(line, DateTime.Now) is not { } mt ||
            MqttPayload.DocGasKhoaQuat(line) is not bool khoa) return null;
        using var doc = JsonDocument.Parse(line);
        var r = doc.RootElement;
        int So(string ten) => r.TryGetProperty(ten, out var x) && x.ValueKind == JsonValueKind.Number
            && x.TryGetInt32(out int n) ? n : -1;
        int ma = So("next"), pk = So("pk"), pn = So("pn"), hl = So("hl"), fan = So("fan");
        if (ma <= 0 || !r.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String ||
            name.GetString() != "SmartHome" || !r.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True ||
            (pk | pn | hl | fan) is not (0 or 1)) return null;
        return new(ma, mt, khoa, pk == 1, pn == 1, hl == 1, fan == 1);
    }

    public static string? MaThietBi(ThietBi tb) => tb switch
    {
        ThietBi.DenPhongKhach => "pk", ThietBi.DenPhongNgu => "pn",
        ThietBi.DenHanhLang => "hl", ThietBi.Quat => "fan", _ => null
    };
}

public sealed partial class UsbEspService
{
    private readonly object _bus = new();
    private SerialPort? _port;
    private string? _cong;
    private int _ma;
    private int _loiLienTiep;
    private int _dangCauHinh;   // > 0: man Ket noi dang tim cong / quet / gui Wi-Fi, du phong khong cham cong

    internal bool DangCauHinh => Volatile.Read(ref _dangCauHinh) > 0;

    // Chay viec cau hinh qua USB; trong luc do DocUsb tra null ngay
    private T DungDuPhong<T>(Func<T> viec)
    {
        Interlocked.Increment(ref _dangCauHinh);
        try { return viec(); }
        finally { Interlocked.Decrement(ref _dangCauHinh); }
    }

    internal void DongCong()
    {
        lock (_bus)
        {
            try { _port?.Dispose(); }
            catch (IOException ex) { _logger.LogDebug(ex, "USB đã rút"); }
            _port = null;
            _ma = 0;
            _loiLienTiep = 0;
        }
    }

    // Only probe USB UART bridges. Never select between multiple SmartHome boards.
    private static IEnumerable<string> CongUsb()
    {
        using var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\USB");
        if (root == null) yield break;
        var active = SerialPort.GetPortNames();
        foreach (var key in root.GetSubKeyNames())
        {
            if (!(key.StartsWith("VID_10C4&", StringComparison.OrdinalIgnoreCase) || key.StartsWith("VID_1A86&", StringComparison.OrdinalIgnoreCase) ||
                key.StartsWith("VID_0403&", StringComparison.OrdinalIgnoreCase) || key.StartsWith("VID_303A&", StringComparison.OrdinalIgnoreCase))) continue;
            using var device = root.OpenSubKey(key);
            if (device == null) continue;
            foreach (var instance in device.GetSubKeyNames())
            {
                using var cfg = device.OpenSubKey(instance + @"\Device Parameters");
                if (cfg?.GetValue("PortName") is string port && active.Contains(port)) yield return port;
            }
        }
    }

    internal AnhUsb? DocUsb(ThietBi? tb, bool bat, CancellationToken ct)
    {
        if (DangCauHinh) return null;
        lock (_bus)
        {
            ct.ThrowIfCancellationRequested();
            if (tb != null && (_ma == 0 || AnhUsb.MaThietBi(tb.Value) == null)) return null;
            string? congChon = _cong;
            if (_ma == 0)
            {
                var ds = CongUsb().Distinct().ToArray();
                if (_cong != null && ds.Contains(_cong)) congChon = _cong;
                else if (ds.Length == 1) congChon = ds[0];
                else return null;
            }
            string Tao(int id) => JsonSerializer.Serialize(new { v = 1, id, cmd = tb == null ? "live" : "set",
                ack = _ma, device = tb == null ? "" : AnhUsb.MaThietBi(tb.Value), value = bat ? "ON" : "OFF" });
            var tin = AnhUsb.Parse(TraoDoi(congChon!, Tao, 900, out _, true, ct));
            if (tin == null && tb != null)
            {
                // Never replay SET. Read back the actual state with a different id.
                _logger.LogWarning("USB thiếu xác nhận {Tb}, đọc lại trạng thái", tb);
                string Doc(int id) => JsonSerializer.Serialize(new { v = 1, id, cmd = "live", ack = _ma });
                tin = AnhUsb.Parse(TraoDoi(congChon!, Doc, 1100, out _, true, ct));
            }
            if (tin == null)
            {
                if (++_loiLienTiep >= 3 || _ma == 0) DongCong();
            }
            else
            {
                _cong = congChon;
                _loiLienTiep = 0;
                _ma = tin.Ma;
            }
            return tin;
        }
    }
}