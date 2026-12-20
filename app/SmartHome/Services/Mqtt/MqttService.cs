using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using SmartHome.Services.Usb;
using MQTTnet.Protocol;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Mqtt;

// Noi Mosquitto luc mo app, mat thi thu lai moi 5 s (vong lap nen). Nghe trang thai ESP32 va cua.
// Log mat broker: lan dau Warning, cac lan sau Debug, noi lai Information kem thoi gian mat va so lan thu.
public sealed partial class MqttService : IMqttService, IHostedService, IAsyncDisposable
{
    private static readonly TimeSpan ThuLaiSau = TimeSpan.FromSeconds(5);

    private readonly CauHinhMqtt _cauHinh;
    private readonly ILogger<MqttService> _logger;
    private readonly IMqttClient _client;
    private readonly CancellationTokenSource _huy = new();
    private Task? _vongLap;
    private volatile bool _daDong;
    private Stopwatch? _matTu;
    private int _soLanThu;
    private volatile bool _esp32Online;
    private volatile TrangThaiCua _cua = TrangThaiCua.KhongRo;
    private readonly ConcurrentDictionary<ThietBi, (bool Bat, bool GiaLap)> _thietBi = new();
    private volatile bool _quatKhoaGas;
    private long _tinMoiTruongCuoi;
    private volatile MoiTruong? _moiTruong;
    private Timer? _canhGac;
    private static readonly TimeSpan HanImLang = TimeSpan.FromMilliseconds(3200);

    public MqttService(IOptions<CauHinhMqtt> cauHinh, ILogger<MqttService> logger, UsbEspService? usb = null)
    {
        _cauHinh = cauHinh.Value;
        _logger = logger;
        _usb = usb;
        _client = new MqttClientFactory().CreateMqttClient();
        _client.ApplicationMessageReceivedAsync += KhiCoTinAsync;
        _client.DisconnectedAsync += KhiMatKetNoiAsync;
    }

    public bool DaKetNoi => _client.IsConnected;
    public bool Esp32Online => _esp32Online;

    public bool QuatBiKhoaGas => Anh?.Khoa ?? _quatKhoaGas;
    public MoiTruong? MoiTruongCuoi => Anh?.MoiTruong ?? _moiTruong;
    public TrangThaiCua Cua => _cua;
    public bool? TrangThaiThietBi(ThietBi thietBi) => Anh is { } a ? a.Doc(thietBi) : _thietBi.TryGetValue(thietBi, out var tin) ? tin.Bat : null;

    public bool? TrangThaiTuEsp32(ThietBi thietBi) =>
        Anh is { } a ? a.Doc(thietBi) : _thietBi.TryGetValue(thietBi, out var tin) && !tin.GiaLap ? tin.Bat : null;

    public void GhiTrangThaiGiaLap(ThietBi thietBi, bool bat)
    {
        _thietBi[thietBi] = (bat, true);
        TrangThaiDoi?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? TrangThaiDoi;
    public event EventHandler<TrangThaiMoi>? CoTrangThaiMoi;
    public event EventHandler<KetQuaCuaEsp32>? CoKetQuaCua;
    public event EventHandler<KetQuaCuaEsp32>? CoKetQuaPin;
    public event EventHandler? CoDotNhap;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (_usb != null) _theoDoi = Task.Run(() => TheoDoiUsbAsync(_huy.Token), CancellationToken.None);
        _vongLap = Task.Run(() => VongKetNoiAsync(_huy.Token), CancellationToken.None);
        _canhGac = new Timer(_ => KiemTraImLang(), null, TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(250));
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_daDong) return;
        await DungVongLapAsync();
    }

    // Huy vong lap roi doi no ket thuc; goi lai hoac goi sau khi dong thi khong lam gi
    private async Task DungVongLapAsync()
    {
        _canhGac?.Dispose();
        try
        {
            await _huy.CancelAsync();
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        if (_vongLap != null) await _vongLap;
        if (_theoDoi != null) await _theoDoi;
    }

    // Doi broker trong appsettings.json: ngat ket noi cu, vong lap tu noi lai voi dia chi moi trong 5 s
    public async Task KetNoiLaiAsync()
    {
        _logger.LogInformation(SuKienLog.KetNoiBroker, "Đổi broker sang {Broker}:{Port}, kết nối lại", _cauHinh.BrokerIp, _cauHinh.Port);
        try
        {
            if (_client.IsConnected) await _client.DisconnectAsync();
        }
        catch (Exception ex) when (ex is MQTTnet.Exceptions.MqttCommunicationException or InvalidOperationException)
        {
            _logger.LogDebug(ex, "Ngắt kết nối cũ lỗi, vòng lặp vẫn tự nối lại");
        }
    }

    public async Task<bool> GuiAsync(string topic, string payload, CancellationToken ct = default)
    {
        if (!_client.IsConnected) return false;
        try
        {
            var tin = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
            var kq = await _client.PublishAsync(tin, ct);
            // PIN khong duoc ghi vao log
            _logger.LogInformation("MQTT gửi {Topic}: {Payload} ({KetQua})", topic,
                topic == MqttPayload.TopicPinSet ? "(đã ẩn)" : payload, kq.IsSuccess ? "đã gửi" : "lỗi");
            return kq.IsSuccess;
        }
        catch (Exception ex) when (ex is MQTTnet.Exceptions.MqttCommunicationException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Gửi {Topic} thất bại vì mất kết nối broker", topic);
            return false;
        }
    }

    // Loi mot lan khong lam chet vong lap
    private async Task VongKetNoiAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (!_client.IsConnected) await ThuKetNoiAsync(ct);
            try
            {
                await Task.Delay(ThuLaiSau, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ThuKetNoiAsync(CancellationToken ct)
    {
        try
        {
            var tuyChon = new MqttClientOptionsBuilder()
                .WithTcpServer(_cauHinh.BrokerIp, _cauHinh.Port)
                .WithClientId(_cauHinh.ClientId)
                .WithCleanSession()
                .Build();
            await _client.ConnectAsync(tuyChon, ct);
            foreach (var topic in MqttPayload.TopicNghe)
                await _client.SubscribeAsync(new MqttClientSubscribeOptionsBuilder().WithTopicFilter(topic).Build(), ct);
            GhiLogDaKetNoi();
            TrangThaiDoi?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            GhiLogKetNoiLoi(ex);
        }
    }

    private void GhiLogDaKetNoi()
    {
        if (_matTu is null)
            _logger.LogInformation(SuKienLog.KetNoiBroker, "Đã kết nối broker {Broker}:{Port}", _cauHinh.BrokerIp, _cauHinh.Port);
        else
            _logger.LogInformation(SuKienLog.KetNoiBroker,
                "Đã kết nối lại broker sau {Giay:F0} s mất kết nối, {SoLan} lần thử", _matTu.Elapsed.TotalSeconds, _soLanThu);
        _matTu = null;
        _soLanThu = 0;
    }

    private void GhiLogKetNoiLoi(Exception ex)
    {
        _soLanThu++;
        if (_matTu is null)
        {
            _matTu = Stopwatch.StartNew();
            _logger.LogWarning(SuKienLog.MatBroker, "Kết nối broker {Broker}:{Port} thất bại vì {LyDo}, thử lại mỗi {Giay} s",
                _cauHinh.BrokerIp, _cauHinh.Port, ex.Message, ThuLaiSau.TotalSeconds);
        }
        else
        {
            _logger.LogDebug("Kết nối broker lần {SoLan} thất bại vì {LyDo}", _soLanThu, ex.Message);
        }
    }

    // Mat broker thi khong con biet ESP32 va cua
    private Task KhiMatKetNoiAsync(MqttClientDisconnectedEventArgs e)
    {
        if (!e.ClientWasConnected) return Task.CompletedTask;
        _matTu = Stopwatch.StartNew();
        _soLanThu = 0;
        _esp32Online = false;
        Interlocked.Exchange(ref _tinMoiTruongCuoi, 0);
        _cua = TrangThaiCua.KhongRo;
        _thietBi.Clear();
        _quatKhoaGas = false;
        if (!_huy.IsCancellationRequested)
            _logger.LogWarning(SuKienLog.MatBroker, "Mất kết nối broker vì {LyDo}, thử lại mỗi {Giay} s",
                e.Reason, ThuLaiSau.TotalSeconds);
        TrangThaiDoi?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    private Task KhiCoTinAsync(MqttApplicationMessageReceivedEventArgs e)
    {
        string topic = e.ApplicationMessage.Topic;
        string payload = e.ApplicationMessage.ConvertPayloadToString() ?? "";
        switch (topic)
        {
            case MqttPayload.TopicEsp32:
                if (payload.Trim() != "online") DoiEsp32(false);
                else if (!e.ApplicationMessage.Retain) DoiEsp32(true);
                break;
            case MqttPayload.TopicCuaState:
                _cua = MqttPayload.DocCua(payload);
                TrangThaiDoi?.Invoke(this, EventArgs.Empty);
                break;
            case MqttPayload.TopicCuaKetQua:
                _logger.LogInformation("MQTT nhận {Topic}: {Payload}", topic, payload);
                DocKetQuaCua(payload);
                break;
            case MqttPayload.TopicPinKetQua:
                if (MqttPayload.DocKetQuaCua(payload) is { } kqPin) CoKetQuaPin?.Invoke(this, kqPin);
                else _logger.LogWarning("Bỏ qua {Topic} vì payload sai dạng", MqttPayload.TopicPinKetQua);
                break;
            case MqttPayload.TopicMoiTruong:
                if (!e.ApplicationMessage.Retain)
                {
                    Interlocked.Exchange(ref _tinMoiTruongCuoi, Stopwatch.GetTimestamp());
                    if (MqttPayload.DocMoiTruong(payload, DateTime.Now) is { } mt) _moiTruong = mt;
                    DocMoiTruong(payload);
                    DoiEsp32(true);
                }
                break;
            case MqttPayload.TopicCanhBao:
                DocCanhBao(payload, e.ApplicationMessage.Retain);
                break;
            default:
                DocStateThietBi(topic, payload, e.ApplicationMessage.Retain);
                break;
        }
        return Task.CompletedTask;
    }

    internal void DocStateThietBi(string topic, string payload, bool tinCu)
    {
        if (MqttPayload.ThietBiTheoTopicState(topic) is not { } thietBi) return;
        if (MqttPayload.DocBatTat(payload) is not { } bat)
        {
            _logger.LogWarning("Bỏ qua {Topic} vì payload sai dạng: {Payload}", topic, payload);
            return;
        }
        _thietBi[thietBi] = (bat, false);
        TrangThaiDoi?.Invoke(this, EventArgs.Empty);
        if (!tinCu) CoTrangThaiMoi?.Invoke(this, new TrangThaiMoi(thietBi, bat));
    }

    // Gas da co trong home/moitruong nen chi lay DOT_NHAP, tranh bao trung
    internal void DocCanhBao(string payload, bool tinCu)
    {
        if (tinCu) return;
        string? loai = MqttPayload.DocLoaiCanhBao(payload);
        if (loai == "DOT_NHAP") CoDotNhap?.Invoke(this, EventArgs.Empty);
        else if (loai != "GAS")
            _logger.LogWarning("Bỏ qua {Topic} vì payload sai dạng: {Payload}", MqttPayload.TopicCanhBao, payload);
    }

    // Chi bao doi khi trang thai khoa quat doi (tin nay den moi 1 s)
    private void DocMoiTruong(string payload)
    {
        if (MqttPayload.DocGasKhoaQuat(payload) is not bool khoa || khoa == _quatKhoaGas) return;
        _quatKhoaGas = khoa;
        TrangThaiDoi?.Invoke(this, EventArgs.Empty);
    }

    // ESP32 gui moi truong moi 1 s; im qua 3,2 s thi coi nhu mat, khong cho broker phat Last Will
    private void KiemTraImLang()
    {
        long cuoi = Interlocked.Read(ref _tinMoiTruongCuoi);
        if (cuoi == 0 || !_esp32Online || !_client.IsConnected) return;
        if (Stopwatch.GetElapsedTime(cuoi) > HanImLang) DoiEsp32(false);
    }

    internal void DoiEsp32(bool online)
    {
        if (_esp32Online == online) return;
        if (online) Interlocked.Exchange(ref _tinMoiTruongCuoi, Stopwatch.GetTimestamp());
        _esp32Online = online;
        if (online) _anh = null;
        if (online) _logger.LogInformation(SuKienLog.Esp32Online, "ESP32 online");
        else _logger.LogWarning(SuKienLog.Esp32Offline, "ESP32 offline, lệnh tới cửa sẽ bị chặn đến khi online lại");
        TrangThaiDoi?.Invoke(this, EventArgs.Empty);
    }

    private void DocKetQuaCua(string payload)
    {
        var kq = MqttPayload.DocKetQuaCua(payload);
        if (kq is null)
        {
            _logger.LogWarning("Bỏ qua {Topic} vì payload sai dạng: {Payload}", MqttPayload.TopicCuaKetQua, payload);
            return;
        }
        CoKetQuaCua?.Invoke(this, kq);
    }

    public async ValueTask DisposeAsync()
    {
        if (_daDong) return;
        _daDong = true;
        await DungVongLapAsync();
        _client.ApplicationMessageReceivedAsync -= KhiCoTinAsync;
        _client.DisconnectedAsync -= KhiMatKetNoiAsync;
        if (_client.IsConnected)
        {
            try
            {
                await _client.DisconnectAsync();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Ngắt broker lúc tắt app lỗi, bỏ qua");
            }
        }
        _client.Dispose();
        _huy.Dispose();
    }
}
