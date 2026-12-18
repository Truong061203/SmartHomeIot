using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SmartHome.Models;

namespace SmartHome.Services.Blynk;

// Event bao_dong len Blynk: gas vua sang CANH_BAO, nguoi la bi tu choi, dot nhap.
// Moi loai cach nhau it nhat 60 s. Gui trong vong lap 1 s; loi mang thi bo, khong gui lai.
public sealed partial class BlynkService
{
    private readonly GioiHanBaoDong _gioiHan = new();
    private readonly ConcurrentQueue<LoaiCanhBao> _choGui = new();
    private string? _gasTruoc;

    private void BaoDong(LoaiCanhBao loai)
    {
        if (_token is null) return;
        if (!_gioiHan.ChoPhep(loai, DateTime.UtcNow)) return;
        _choGui.Enqueue(loai);
    }

    private void KhiCoNguoiLa(object? sender, EventArgs e) => BaoDong(LoaiCanhBao.NguoiLa);

    private void KhiCoDotNhap(object? sender, EventArgs e) => BaoDong(LoaiCanhBao.DotNhap);

    private void XetGas(string trangThai)
    {
        if (BlynkApi.GasVuaCanhBao(_gasTruoc, trangThai)) BaoDong(LoaiCanhBao.Gas);
        _gasTruoc = trangThai;
    }

    private async Task GuiBaoDongAsync(string token, CancellationToken ct)
    {
        while (_choGui.TryDequeue(out var loai))
        {
            using var kq = await _http.GetAsync(BlynkApi.UrlSuKien(token, BlynkApi.MoTaBaoDong(loai)), ct);
            if (kq.IsSuccessStatusCode) _logger.LogInformation("Đã gửi event bao_dong lên Blynk: {Loai}", loai);
            else _logger.LogWarning("Blynk từ chối event bao_dong {Loai}: HTTP {Ma}", loai, (int)kq.StatusCode);
        }
    }
}
