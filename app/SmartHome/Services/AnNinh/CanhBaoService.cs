using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Blynk;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.AnNinh;

// Moi giay xet gas va ESP32 offline; dot nhap nhan tu MQTT; nguoi la do nhan dien ghi san, o day chi bao popup.
public sealed class CanhBaoService(IMqttService mqtt, IRaVaoService raVao, ILogger<CanhBaoService> logger)
    : BackgroundService, ICanhBaoService
{
    // Cong them sau khi app danh dau offline (im lang 12 s), bo qua nhung lan rot ngan
    private static readonly TimeSpan ChoOffline = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Nhip = TimeSpan.FromSeconds(1);

    private readonly XetCanhBao _xet = new(ChoOffline);
    private readonly GioiHanBaoDong _gioiHan = new();
    private volatile CanhBao? _gasDangBao;

    public CanhBao? GasDangBao => _gasDangBao;
    public event EventHandler<CanhBao>? CoCanhBao;
    public event EventHandler<LoaiCanhBao>? HetCanhBao;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        mqtt.CoDotNhap += KhiCoDotNhap;
        raVao.CoNguoiLa += KhiCoNguoiLa;
        var troi = Stopwatch.StartNew();
        using var nhip = new PeriodicTimer(Nhip);
        try
        {
            while (await nhip.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await XetGasAsync();
                    await XetOfflineAsync(troi.Elapsed);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Xét cảnh báo lỗi, thử lại ở nhịp sau");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogDebug("Dừng theo dõi cảnh báo");
        }
        finally
        {
            mqtt.CoDotNhap -= KhiCoDotNhap;
            raVao.CoNguoiLa -= KhiCoNguoiLa;
        }
    }

    private async Task XetGasAsync()
    {
        var mt = mqtt.MoiTruongCuoi;
        switch (_xet.XetGas(mt?.TrangThaiGas))
        {
            case KetQuaXet.BatDau:
                logger.LogWarning(SuKienLog.CanhBaoGas, "Gas vượt ngưỡng cảnh báo, giá trị {Gas}", mt!.Gas);
                var canhBao = Tao(LoaiCanhBao.Gas, $"Gas vượt ngưỡng · giá trị {mt.Gas}, quạt hút tự bật");
                _gasDangBao = canhBao;
                await BaoVaGhiAsync(canhBao);
                break;
            case KetQuaXet.KetThuc:
                logger.LogInformation(SuKienLog.CanhBaoGas, "Gas hết cảnh báo, giá trị {Gas}", mt!.Gas);
                _gasDangBao = null;
                HetCanhBao?.Invoke(this, LoaiCanhBao.Gas);
                break;
        }
    }

    private async Task XetOfflineAsync(TimeSpan bayGio)
    {
        switch (_xet.XetOffline(mqtt.Esp32Online, bayGio))
        {
            case KetQuaXet.BatDau:
                // MqttService da ghi log luc rot nen khong ghi lai
                await BaoVaGhiAsync(Tao(LoaiCanhBao.Offline, mqtt.DaKetNoi
                    ? "ESP32 mất kết nối · đèn, quạt và cửa tạm không điều khiển được từ app"
                    : "Mất kết nối MQTT · không nhận được trạng thái ESP32"));
                break;
            case KetQuaXet.KetThuc:
                HetCanhBao?.Invoke(this, LoaiCanhBao.Offline);
                break;
        }
    }

    private void KhiCoDotNhap(object? sender, EventArgs e)
    {
        logger.LogWarning(SuKienLog.DotNhap, "ESP32 báo đột nhập: sai PIN hoặc vân tay quá 3 lần");
        _ = BaoVaGhiAsync(Tao(LoaiCanhBao.DotNhap, "Nghi đột nhập · sai PIN hoặc vân tay quá 3 lần"));
    }

    // Nhan dien ghi nguoi la moi ~10 s khi ho con dung do; popup chi hien lai sau 60 s
    private void KhiCoNguoiLa(object? sender, EventArgs e)
    {
        if (_gioiHan.ChoPhep(LoaiCanhBao.NguoiLa, DateTime.UtcNow))
            Bao(Tao(LoaiCanhBao.NguoiLa, "Người lạ trước camera · đã từ chối mở cửa"));
    }

    private static CanhBao Tao(LoaiCanhBao loai, string noiDung) =>
        new() { ThoiGian = DateTime.Now, Loai = loai, NoiDung = noiDung };

    // Bao truoc, ghi sau: CSDL loi thi nguoi dung van thay canh bao
    private async Task BaoVaGhiAsync(CanhBao canhBao)
    {
        Bao(canhBao);
        try
        {
            await raVao.GhiCanhBaoAsync(canhBao);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ghi cảnh báo {Loai} vào CSDL thất bại, popup vẫn hiện", canhBao.Loai);
        }
    }

    private void Bao(CanhBao canhBao)
    {
        try
        {
            CoCanhBao?.Invoke(this, canhBao);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Hiện cảnh báo {Loai} lỗi", canhBao.Loai);
        }
    }
}
