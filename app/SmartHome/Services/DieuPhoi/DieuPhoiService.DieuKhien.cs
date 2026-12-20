using Microsoft.Extensions.Logging;
using Serilog.Context;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Mqtt;

namespace SmartHome.Services.DieuPhoi;

// Bat/tat den, quat: gui home/.../set roi cho ESP32 bao dung trang thai tren topic state, toi da _choPhanHoi. Khong gui lai.
// thoi_gian_ms chi ghi khi ESP32 xac nhan, tinh tu luc nhan lenh den luc co tin state.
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
        bool cheDoMock = _cheDoMock();
        bool usb = _mqtt.QuaUsb;
        bool coTheGui = usb || (_mqtt.DaKetNoi && (cheDoMock || _mqtt.Esp32Online));
        var kq = QuyTacDieuKhien.KiemTra(yeuCau, coTheGui, _mqtt.QuatBiKhoaGas);
        bool giaLap = !usb && cheDoMock && !_mqtt.Esp32Online;
        if (usb && kq == null)
        {
            if (await _mqtt.GuiUsbAsync(yeuCau.ThietBi, yeuCau.Bat, ct))
            {
                dong.ThoiGianPhanHoi = DateTime.Now;
                dong.ThoiGianMs = (int)(dong.ThoiGianPhanHoi.Value - dong.ThoiGianGui).TotalMilliseconds;
                kq = KetQuaDieuKhien.DaXacNhan;
            }
            else kq = yeuCau.ThietBi == ThietBi.Quat && !yeuCau.Bat && _mqtt.QuatBiKhoaGas
                ? KetQuaDieuKhien.QuatBiKhoa : KetQuaDieuKhien.KhongPhanHoi;
        }
        kq ??= giaLap ? await GuiKhongChoAsync(dong, ct) : await GuiVaChoStateAsync(yeuCau, dong, ct);
        if (giaLap)
        {
            _logger.LogWarning("Chế độ mock: vẫn gửi lệnh {Lenh} cho {ThietBi} dù ESP32 đang offline", dong.Lenh, yeuCau.ThietBi);
            if (kq == KetQuaDieuKhien.DaGui) _mqtt.GhiTrangThaiGiaLap(yeuCau.ThietBi, yeuCau.Bat);
        }
        GhiLogDieuKhien(yeuCau, kq.Value, dong);
        (dong.KetQua, dong.LyDo) = QuyTacDieuKhien.VaoNhatKy(kq.Value);
        await GhiNhatKyAsync(dong);
        return kq.Value;
    }

    private async Task<KetQuaDieuKhien> GuiKhongChoAsync(NhatKyLenh dong, CancellationToken ct) =>
        await _mqtt.GuiAsync(MqttPayload.TopicSetThietBi(dong.ThietBi)!, dong.Lenh, ct)
            ? KetQuaDieuKhien.DaGui : KetQuaDieuKhien.MatKetNoi;

    // Nghe state truoc khi gui de khong lo phan hoi den nhanh.
    // Firmware khong bao state khi lenh trung trang thai dang co, nen truong hop do khong cho.
    private async Task<KetQuaDieuKhien> GuiVaChoStateAsync(YeuCauDieuKhien yeuCau, NhatKyLenh dong, CancellationToken ct)
    {
        bool daSan = _mqtt.TrangThaiTuEsp32(yeuCau.ThietBi) == yeuCau.Bat;
        var cho = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void KhiCoTrangThai(object? s, TrangThaiMoi tin)
        {
            if (tin.ThietBi == yeuCau.ThietBi && tin.Bat == yeuCau.Bat) cho.TrySetResult();
        }
        _mqtt.CoTrangThaiMoi += KhiCoTrangThai;
        try
        {
            var gui = await GuiKhongChoAsync(dong, ct);
            if (gui != KetQuaDieuKhien.DaGui) return gui;
            if (daSan) return KetQuaDieuKhien.DaSan;
            // Lenh da di roi: khong huy giua chung (dong man hinh) de lich su van co dong nay
            await cho.Task.WaitAsync(_choPhanHoi(), CancellationToken.None);
            dong.ThoiGianPhanHoi = DateTime.Now;
            dong.ThoiGianMs = (int)(dong.ThoiGianPhanHoi.Value - dong.ThoiGianGui).TotalMilliseconds;
            return KetQuaDieuKhien.DaXacNhan;
        }
        catch (TimeoutException)
        {
            // Gas vua len trong luc gui: firmware giu quat bat
            return yeuCau.ThietBi == ThietBi.Quat && !yeuCau.Bat && _mqtt.QuatBiKhoaGas
                ? KetQuaDieuKhien.QuatBiKhoa : KetQuaDieuKhien.KhongPhanHoi;
        }
        finally
        {
            _mqtt.CoTrangThaiMoi -= KhiCoTrangThai;
        }
    }

    private void GhiLogDieuKhien(YeuCauDieuKhien yeuCau, KetQuaDieuKhien kq, NhatKyLenh dong)
    {
        if (kq == KetQuaDieuKhien.KhongPhanHoi)
            _logger.LogWarning(SuKienLog.DieuKhienThietBi, "Đã gửi lệnh {Lenh} cho {ThietBi} của {TenDangNhap} nhưng ESP32 không báo trạng thái sau {Ms} ms, không gửi lại",
                dong.Lenh, yeuCau.ThietBi, yeuCau.TenDangNhap, (int)_choPhanHoi().TotalMilliseconds);
        else if (QuyTacDieuKhien.ThanhCong(kq))
            _logger.LogInformation(SuKienLog.DieuKhienThietBi, "Gửi lệnh {Lenh} cho {ThietBi} theo yêu cầu của {TenDangNhap} bằng {Nguon}: {KetQua}, ESP32 phản hồi sau {Ms} ms",
                dong.Lenh, yeuCau.ThietBi, yeuCau.TenDangNhap, yeuCau.Nguon, kq, dong.ThoiGianMs);
        else
            _logger.LogWarning(SuKienLog.LenhBiChan, "Lệnh {Lenh} cho {ThietBi} của {TenDangNhap} không thực hiện được: {LyDo}",
                dong.Lenh, yeuCau.ThietBi, yeuCau.TenDangNhap, kq);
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
