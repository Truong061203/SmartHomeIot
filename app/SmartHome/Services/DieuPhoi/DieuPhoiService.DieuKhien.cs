using Microsoft.Extensions.Logging;
using Serilog.Context;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Mqtt;

namespace SmartHome.Services.DieuPhoi;

// Bat/tat den, quat. Khong cho ESP32 tra loi: trang thai that den tu topic state (retained) cua ESP32.
public sealed partial class DieuPhoiService
{
    public async Task<KetQuaDieuKhien> DieuKhienAsync(YeuCauDieuKhien yeuCau, CancellationToken ct = default)
    {
        string maLenh = MaLenh.TaoMoi();
        using var _ = LogContext.PushProperty("MaLenhHienThi", $" {{{maLenh}}}");
        var dong = new NhatKyLenh
        {
            MaLenh = maLenh, ThoiGianGui = DateTime.Now, NguoiDungId = yeuCau.NguoiDungId > 0 ? yeuCau.NguoiDungId : null,
            Nguon = yeuCau.Nguon, ThietBi = yeuCau.ThietBi, Lenh = QuyTacDieuKhien.Lenh(yeuCau.Bat),
        };
        bool coTheGui = _cheDoMock ? _mqtt.DaKetNoi : _mqtt.DaKetNoi && _mqtt.Esp32Online;
        var kq = QuyTacDieuKhien.KiemTra(yeuCau, coTheGui, _mqtt.QuatBiKhoaGas);
        if (kq is null)
        {
            string topic = MqttPayload.TopicSetThietBi(yeuCau.ThietBi)!;
            bool daGui = await _mqtt.GuiAsync(topic, dong.Lenh, ct);
            kq = daGui ? KetQuaDieuKhien.DaGui : KetQuaDieuKhien.MatKetNoi;
            dong.ThoiGianPhanHoi = DateTime.Now;
            dong.ThoiGianMs = (int)(dong.ThoiGianPhanHoi.Value - dong.ThoiGianGui).TotalMilliseconds;
        }
        if (_cheDoMock && !_mqtt.Esp32Online)
        {
            _logger.LogWarning("Chế độ mock: vẫn gửi lệnh {Lenh} cho {ThietBi} dù ESP32 đang offline", dong.Lenh, yeuCau.ThietBi);
            if (kq == KetQuaDieuKhien.DaGui) _mqtt.GhiTrangThaiGiaLap(yeuCau.ThietBi, yeuCau.Bat);
        }
        GhiLogDieuKhien(yeuCau, kq.Value, dong.Lenh);
        (dong.KetQua, dong.LyDo) = QuyTacDieuKhien.VaoNhatKy(kq.Value);
        await GhiNhatKyAsync(dong);
        return kq.Value;
    }

    private void GhiLogDieuKhien(YeuCauDieuKhien yeuCau, KetQuaDieuKhien kq, string lenh)
    {
        if (kq == KetQuaDieuKhien.DaGui)
            _logger.LogInformation(SuKienLog.DieuKhienThietBi, "Gửi lệnh {Lenh} cho {ThietBi} theo yêu cầu của {TenDangNhap} bằng {Nguon}",
                lenh, yeuCau.ThietBi, yeuCau.TenDangNhap, yeuCau.Nguon);
        else
            _logger.LogWarning(SuKienLog.LenhBiChan, "Không gửi lệnh {Lenh} cho {ThietBi} của {TenDangNhap}: {LyDo}",
                lenh, yeuCau.ThietBi, yeuCau.TenDangNhap, kq);
    }

    // Loi CSDL khong lam hong viec bat/tat den
    private async Task GhiNhatKyAsync(NhatKyLenh dong)
    {
        try
        {
            await _nhatKy.GhiAsync(dong);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ghi lịch sử lệnh {Lenh} vào CSDL thất bại, bỏ qua dòng này", dong.Lenh);
        }
    }
}
