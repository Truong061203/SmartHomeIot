using System.Net;
using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartHome.Models;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Interfaces;
using SmartHome.Services.Security;

namespace SmartHome.Services.Blynk;

// Cau noi Blynk cloud moi 1 s: doc V0, V4-V7 (lenh tu dien thoai) -> bo dieu phoi (nguon Remote);
// day nhiet do, do am, gas, den, quat, cua, ESP32 online len V1-V9; gui event bao_dong (BlynkService.BaoDong.cs).
// Khong ghi token/URL vao log.
public sealed partial class BlynkService : IBlynkService, IHostedService, IDisposable
{
    private static readonly TimeSpan Chu = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan NghiSauLenh = TimeSpan.FromSeconds(3);
    private const string TenBlynk = "blynk";

    private readonly ICaiDatService _caiDat;
    private readonly IMqttService _mqtt;
    private readonly IDieuPhoiService _dieuPhoi;
    private readonly IRaVaoService _raVao;
    private readonly ILogger<BlynkService> _logger;
    private readonly HttpClient _http = new() { BaseAddress = new Uri("https://blynk.cloud"), Timeout = TimeSpan.FromSeconds(5) };
    private readonly CancellationTokenSource _huy = new();
    private readonly Dictionary<int, string> _nen = [];      // gia tri doc lan truoc (de bat thay doi)
    private readonly Dictionary<int, string> _daDay = [];    // gia tri da day len
    private readonly Dictionary<int, DateTime> _imDen = [];  // khong day pin nay den gio nay
    private volatile string? _token;
    private volatile bool _daKetNoi;
    private volatile string? _loi;
    private bool _canNenMoi = true;
    private Task? _vongLap;

    public BlynkService(ICaiDatService caiDat, IMqttService mqtt, IDieuPhoiService dieuPhoi, IRaVaoService raVao,
        ILogger<BlynkService> logger)
    {
        _caiDat = caiDat;
        _mqtt = mqtt;
        _dieuPhoi = dieuPhoi;
        _raVao = raVao;
        _logger = logger;
    }

    public bool CoToken => _token is not null;
    public bool DaKetNoi => _daKetNoi;
    public string? Loi => _loi;
    public event EventHandler? TrangThaiDoi;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _token = MaHoaToken.Giai(_caiDat.Doc().BlynkToken);
        _raVao.CoNguoiLa += KhiCoNguoiLa;
        _mqtt.CoDotNhap += KhiCoDotNhap;
        _vongLap = Task.Run(() => VongLapAsync(_huy.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _raVao.CoNguoiLa -= KhiCoNguoiLa;
        _mqtt.CoDotNhap -= KhiCoDotNhap;
        await _huy.CancelAsync();
        if (_vongLap is not null) await Task.WhenAny(_vongLap, Task.Delay(2000, CancellationToken.None));
    }

    public void Dispose()
    {
        _http.Dispose();
        _huy.Dispose();
    }

    public async Task<KetQuaBlynk> KiemTraAsync(string token, CancellationToken ct = default)
    {
        try
        {
            using var kq = await _http.GetAsync(BlynkApi.UrlDoc(token.Trim(), [BlynkApi.PinMoCua]), ct);
            if (kq.IsSuccessStatusCode) return KetQuaBlynk.Ok;
            return kq.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                ? KetQuaBlynk.TokenSai : KetQuaBlynk.MatInternet;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return KetQuaBlynk.MatInternet;
        }
    }

    public void LuuToken(string? token)
    {
        string? sach = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        var caiDat = _caiDat.Doc();
        caiDat.BlynkToken = sach is null ? null : MaHoaToken.Ma(sach);
        _caiDat.Luu(caiDat);
        _token = sach;
        _canNenMoi = true;
        DatTrangThai(false, null);
        _logger.LogInformation("{HanhDong} token Blynk", sach is null ? "Đã xóa" : "Đã lưu");
    }

    private async Task VongLapAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            string? token = _token;
            if (token is not null) await MotVongAsync(token, ct);
            try { await Task.Delay(Chu, ct); } catch (OperationCanceledException) { return; }
        }
    }

    private async Task MotVongAsync(string token, CancellationToken ct)
    {
        try
        {
            var doc = await DocPinAsync(token, ct);
            if (doc is null) return;
            bool nenMoi = _canNenMoi;
            _canNenMoi = false;
            foreach (var (pin, giaTri) in doc)
            {
                bool doi = _nen.TryGetValue(pin, out string? cu) && cu != giaTri;
                _nen[pin] = giaTri;
                if (doi && !nenMoi) await XuLyLenhAsync(token, pin, giaTri, ct);
            }
            await DayTrangThaiAsync(token, ct);
            await GuiBaoDongAsync(token, ct);
            DatTrangThai(true, null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            if (_daKetNoi || _loi is null) _logger.LogWarning("Mất kết nối Blynk ({Loai})", ex.GetType().Name);
            _canNenMoi = true; // noi lai: bo lenh cu
            DatTrangThai(false, "Không tới được blynk.cloud");
        }
    }

    private async Task<Dictionary<int, string>?> DocPinAsync(string token, CancellationToken ct)
    {
        using var kq = await _http.GetAsync(BlynkApi.UrlDoc(token, BlynkApi.PinNhanLenh), ct);
        if (kq.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            DatTrangThai(false, "Token không đúng");
            return null;
        }
        kq.EnsureSuccessStatusCode();
        return BlynkApi.DocTraLoi(await kq.Content.ReadAsStringAsync(ct));
    }

    private async Task XuLyLenhAsync(string token, int pin, string giaTri, CancellationToken ct)
    {
        bool bat = giaTri == "1";
        if (pin == BlynkApi.PinMoCua)
        {
            if (!bat) return;
            var ph = await _dieuPhoi.MoCuaAsync(new YeuCauMoCua(0, TenBlynk, true, NguonLenh.Remote) { HoTen = "Blynk" }, ct);
            _logger.LogInformation("Lệnh mở cửa từ Blynk: {KetQua}", ph.KetQua);
            await GhiAsync(token, [new(BlynkApi.PinMoCua, "0")], ct);
            _nen[BlynkApi.PinMoCua] = "0";
            return;
        }
        var thietBi = BlynkApi.ThietBiTheoPin(pin);
        if (thietBi is null) return;
        var kq = await _dieuPhoi.DieuKhienAsync(
            new YeuCauDieuKhien(0, TenBlynk, VaiTro.ThanhVien, thietBi.Value, bat, NguonLenh.Remote), ct);
        _logger.LogInformation("Lệnh {ThietBi} từ Blynk: {KetQua}", thietBi, kq);
        _daDay[pin] = giaTri;
        _imDen[pin] = DateTime.UtcNow + NghiSauLenh;
        if (!QuyTacDieuKhien.ThanhCong(kq)) _daDay.Remove(pin); // tu choi, khong phan hoi: day lai trang thai that
    }

    private async Task DayTrangThaiAsync(string token, CancellationToken ct)
    {
        var can = new Dictionary<int, string>();
        var mt = _mqtt.MoiTruongCuoi;
        if (mt is not null)
        {
            can[BlynkApi.PinNhietDo] = BlynkApi.So(mt.NhietDo);
            can[BlynkApi.PinDoAm] = BlynkApi.So(mt.DoAm);
            can[BlynkApi.PinGas] = BlynkApi.So(mt.Gas);
            XetGas(mt.TrangThaiGas);
        }
        can[BlynkApi.PinEsp32] = BlynkApi.GiaTriBatTat(_mqtt.DaKetNoi && _mqtt.Esp32Online);
        foreach (var t in BlynkApi.CacThietBi)
            if (_mqtt.TrangThaiThietBi(t) is bool b) can[BlynkApi.PinThietBi(t)] = BlynkApi.GiaTriBatTat(b);
        if (BlynkApi.GiaTriCua(_mqtt.Cua) is string c) can[BlynkApi.PinCua] = c;

        var gio = DateTime.UtcNow;
        var doi = can.Where(p => (!_imDen.TryGetValue(p.Key, out var han) || han <= gio)
                                 && (!_daDay.TryGetValue(p.Key, out string? cu) || cu != p.Value)).ToList();
        if (doi.Count == 0) return;
        await GhiAsync(token, doi, ct);
        foreach (var p in doi)
        {
            _daDay[p.Key] = p.Value;
            _nen[p.Key] = p.Value; // gia tri day len khong tinh la lenh tu dien thoai
        }
    }

    private async Task GhiAsync(string token, IEnumerable<KeyValuePair<int, string>> giaTri, CancellationToken ct)
    {
        using var kq = await _http.GetAsync(BlynkApi.UrlGhi(token, giaTri), ct);
        kq.EnsureSuccessStatusCode();
    }

    private void DatTrangThai(bool ketNoi, string? loi)
    {
        if (_daKetNoi == ketNoi && _loi == loi) return;
        _daKetNoi = ketNoi;
        _loi = loi;
        TrangThaiDoi?.Invoke(this, EventArgs.Empty);
    }
}
