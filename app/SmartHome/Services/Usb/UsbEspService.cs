using System.IO;
using System.IO.Ports;
using Microsoft.Extensions.Logging;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Usb;

public sealed partial class UsbEspService : IUsbEspService
{
    private const int Baud = 115200;
    private const int ThuHandshake = 3;
    private const int ChoHandshakeMs = 750;
    private const int ChoQuetMs = 10000;
    private const int ChoKetNoiMs = 25000;   // ESP32 thu mang toi da 15 s + thu broker

    private readonly ILogger<UsbEspService> _logger;
    private int _id;

    public UsbEspService(ILogger<UsbEspService> logger) => _logger = logger;

    private string? _uuTien;
    public string[] CongHienTai() => LocUsb(SerialPort.GetPortNames(), DocTenCong());

    internal static string[] LocUsb(IEnumerable<string> ports, Dictionary<string, (string MoTa, bool QuaUsb)> ten) =>
        ports.Where(c => ten.TryGetValue(c, out var t) && t.QuaUsb).Distinct().Order().ToArray();

    // Chi thu cac cong USB; cong nao ESP32 tra loi handshake thi gan Esp
    public Task<KetQuaTimEsp> TimEspAsync(CancellationToken ct = default) => Task.Run(() => DungDuPhong(() =>
    {
        var ten = DocTenCong();
        var ds = new List<CongCom>();
        var ban = new List<string>();
        var ports = LocUsb(SerialPort.GetPortNames(), ten);
        if (!ports.Contains(_uuTien)) _uuTien = null;
        foreach (string cong in ports.OrderByDescending(c => c == _uuTien))
        {
            ct.ThrowIfCancellationRequested();
            var esp = Handshake(cong, ct, out var loi);
            var (moTa, quaUsb) = ten.TryGetValue(cong, out var t) ? t : ("Cổng nối tiếp", false);
            _logger.LogDebug("Thử cổng {Cong} ({MoTa}): {KetQua}", cong, moTa, esp is not null ? "ESP32" : loi.ToString());
            ds.Add(new CongCom(cong, moTa, quaUsb, esp));
            if (esp != null) _uuTien ??= cong;
            if (esp is null && loi == LoiUsb.CongBan) ban.Add(cong);
        }
        _logger.LogInformation("Tìm ESP32 qua USB: {SoCong} cổng, {SoEsp} bo mạch trả lời, cổng đang bận: {Ban}",
            ds.Count, ds.Count(c => c.Esp is not null), string.Join(", ", ban));
        return new KetQuaTimEsp(ds, ban);
    }), ct);

    public Task<KetQuaUsb> QuetWifiAsync(string cong, CancellationToken ct = default) => Task.Run(() => DungDuPhong(() =>
    {
        var tt = UsbPhanHoi.DocTrangThai(GuiLenh(cong, "status", null, null, null, 1200, ct, out _));
        var kq = GuiLenh(cong, "scan", null, null, null, ChoQuetMs, ct, out var loi);
        var result = kq is null ? new KetQuaUsb(loi) : UsbPhanHoi.DocQuet(kq);
        _logger.LogInformation("Quét Wi-Fi {Cong}: {Loi}, {SoMang} mạng", cong, result.Loi, result.DanhSachMang.Count);
        return result with { TrangThai = tt };
    }), ct);

    public Task<KetQuaUsb> KetNoiAsync(string cong, string ssid, string matKhau, string broker, CancellationToken ct = default) =>
        Task.Run(() => DungDuPhong(() =>
        {
            if (Handshake(cong, ct, out var err) == null) return new KetQuaUsb(err);
            // Khong log matKhau
            _logger.LogInformation("Gửi cấu hình Wi-Fi {Ssid} và broker {Broker} cho ESP32 qua {Cong}", ssid, broker, cong);
            var kq = GuiLenh(cong, "connect", ssid, matKhau, broker, ChoKetNoiMs, ct, out var loi);
            var ketQua = kq is null ? new KetQuaUsb(loi) : UsbPhanHoi.DocKetNoi(kq);
            _logger.LogInformation("ESP32 trả lời cấu hình Wi-Fi: {Loi}", ketQua.Loi);
            return ketQua;
        }), ct);

    // Khong do cong chua xac minh la USB.
    private Dictionary<string, (string MoTa, bool QuaUsb)> DocTenCong()
    {
        try { return TenCongCom.Doc(); }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            _logger.LogDebug(ex, "Không xác định được cổng USB từ registry");
            return [];
        }
    }

    private EspUsb? Handshake(string cong, CancellationToken ct, out LoiUsb loi)
    {
        loi = LoiUsb.KhongTraLoi;
        for (int lan = 0; lan < ThuHandshake; lan++)
        {
            string? dong = GuiLenh(cong, "handshake", null, null, null, ChoHandshakeMs, ct, out loi);
            if (dong is not null) return UsbPhanHoi.DocHandshake(dong, cong);
            // Cong ban hoac khong ghi duoc thi thu lai cung vo ich
            if (loi is LoiUsb.CongBan or LoiUsb.KhongGhiDuoc) return null;
        }
        return null;
    }

    // Mo cong, gui mot lenh, doi dong phan hoi co dung id. null = loi (xem tham so loi)
    private string? GuiLenh(string cong, string cmd, string? ssid, string? matKhau, string? broker,
        int choMs, CancellationToken ct, out LoiUsb loi)
    {
        lock (_bus)
        {
            DongCong();
            return TraoDoi(cong, x => UsbPhanHoi.TaoLenh(x, cmd, ssid, matKhau, broker), choMs, out loi, false, ct);
        }
    }

    private string? TraoDoi(string cong, Func<int,string> tao, int choMs, out LoiUsb loi, bool giu, CancellationToken ct)
    {
        loi = LoiUsb.KhongTraLoi;
        int id = Interlocked.Increment(ref _id);
        try
        {
            ct.ThrowIfCancellationRequested();
            var port = _port ??= new SerialPort(cong, Baud) { ReadTimeout = 100, WriteTimeout = 1000, NewLine = "\n", Encoding = System.Text.Encoding.UTF8,
                // Khong keo DTR/RTS de ESP32 khong bi reset khi mo cong
                DtrEnable = false, RtsEnable = false };
            if (!port.IsOpen) port.Open();
            port.DiscardInBuffer();
            port.WriteLine(tao(id));
            var dong = new System.Text.StringBuilder();
            var chunk = new char[2048];
            var luc = System.Diagnostics.Stopwatch.StartNew();
            while (luc.ElapsedMilliseconds < choMs)
            {
                ct.ThrowIfCancellationRequested();
                int n;
                try { n = port.Read(chunk, 0, chunk.Length); }
                catch (TimeoutException) { continue; }
                for (int i = 0; i < n; i++)
                {
                    if (chunk[i] != (char)10)
                    {
                        if (dong.Length < 32768) dong.Append(chunk[i]);
                        continue;
                    }
                    var line = dong.ToString().Trim();
                    dong.Clear();
                    if (UsbPhanHoi.LaPhanHoi(line, id)) return line;
                }
            }
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            loi = LoiUsb.CongBan;
            return null;
        }
        catch (TimeoutException ex)
        {
            // Chi WriteLine nem ra day (timeout khi doc da bat trong vong lap)
            _logger.LogDebug(ex, "Ghi vào cổng {Cong} quá thời gian, bỏ qua cổng này", cong);
            loi = LoiUsb.KhongGhiDuoc;
            return null;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
        {
            _logger.LogDebug(ex, "Không mở được cổng {Cong}", cong);
            return null;
        }
        finally { if (!giu) DongCong(); }
    }
}
