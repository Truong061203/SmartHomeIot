using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.DieuPhoi;

// Mo cua: kiem quyen va an toan (QuyTacMoCua), gui home/cua/set, cho ESP32 tra ket qua tren home/cua/ketqua.
// Moi lan mot lenh; ghi nhat_ky_lenh moi lenh, log_ra_vao khi da mo hoac khong co quyen.
public sealed partial class DieuPhoiService : IDieuPhoiService, IDisposable
{
    private const string TopicCuaSet = "home/cua/set";

    private readonly IMqttService _mqtt;
    private readonly INhatKyLenhService _nhatKy;
    private readonly IRaVaoService _raVao;
    private readonly ILogger<DieuPhoiService> _logger;
    private readonly Func<TimeSpan> _choPhanHoi;
    private readonly Func<TimeSpan> _choGiuaHaiLan;
    private readonly Func<bool> _cheDoMock;
    private readonly SemaphoreSlim _motLenh = new(1, 1);
    private readonly Stopwatch _dongHo = Stopwatch.StartNew();
    private TimeSpan? _lanMoBangMat;

    public DieuPhoiService(IMqttService mqtt, INhatKyLenhService nhatKy, IRaVaoService raVao,
        DieuPhoiCauHinh cauHinh, ILogger<DieuPhoiService> logger)
    {
        _mqtt = mqtt;
        _nhatKy = nhatKy;
        _raVao = raVao;
        _logger = logger;
        _choPhanHoi = cauHinh.ChoPhanHoi;
        _choGiuaHaiLan = cauHinh.ChoGiuaHaiLan;
        _cheDoMock = cauHinh.CheDoMock;
    }

    public event EventHandler<SuKienMoCua>? CoKetQuaMoCua;

    public bool CheDoMock => _cheDoMock();

    public void Dispose() => _motLenh.Dispose();

    public async Task<PhanHoiMoCua> MoCuaAsync(YeuCauMoCua yeuCau, CancellationToken ct = default)
    {
        if (!await _motLenh.WaitAsync(0, ct)) return new PhanHoiMoCua(KetQuaMoCua.DangBan);
        string maLenh = MaLenh.TaoMoi();
        using var _ = LogContext.PushProperty("MaLenhHienThi", $" {{{maLenh}}}");
        try
        {
            var dong = new NhatKyLenh
            {
                MaLenh = maLenh, ThoiGianGui = DateTime.Now, NguoiDungId = yeuCau.NguoiDungId > 0 ? yeuCau.NguoiDungId : null,
                Nguon = yeuCau.Nguon, ThietBi = ThietBi.Cua, Lenh = "OPEN",
            };
            var phanHoi = await XuLyAsync(yeuCau, dong, ct);
            if (phanHoi.KetQua == KetQuaMoCua.ChoLai) return phanHoi;
            BaoKetQua(yeuCau, phanHoi);
            await GhiCsdlAsync(yeuCau, dong, phanHoi);
            return phanHoi;
        }
        finally
        {
            _motLenh.Release();
        }
    }

    private async Task<PhanHoiMoCua> XuLyAsync(YeuCauMoCua yeuCau, NhatKyLenh dong, CancellationToken ct)
    {
        bool trongCho = _lanMoBangMat is { } lan && _dongHo.Elapsed - lan < _choGiuaHaiLan();
        var chan = QuyTacMoCua.KiemTraTruocKhiGui(yeuCau, trongCho, _mqtt.DaKetNoi && _mqtt.Esp32Online);
        if (chan is { } kq)
        {
            if (kq != KetQuaMoCua.ChoLai)
                _logger.LogInformation(SuKienLog.LenhBiChan, "Không gửi lệnh mở cửa của {TenDangNhap}: {LyDo}",
                    yeuCau.TenDangNhap, kq);
            return new PhanHoiMoCua(kq);
        }
        BaoKetQua(yeuCau, new PhanHoiMoCua(KetQuaMoCua.DangGui));
        var phanHoi = await GuiVaChoAsync(yeuCau, dong, ct);
        if (phanHoi.KetQua == KetQuaMoCua.DaMo && yeuCau.Nguon == NguonLenh.Face) _lanMoBangMat = _dongHo.Elapsed;
        return phanHoi;
    }

    // Nghe ket qua truoc khi gui de khong lo phan hoi den nhanh
    private async Task<PhanHoiMoCua> GuiVaChoAsync(YeuCauMoCua yeuCau, NhatKyLenh dong, CancellationToken ct)
    {
        var cho = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        void KhiCoKetQua(object? s, KetQuaCuaEsp32 kq)
        {
            if (QuyTacMoCua.LaPhanHoiCua(yeuCau.TenDangNhap, kq.By)) cho.TrySetResult(kq.Kq);
        }
        _mqtt.CoKetQuaCua += KhiCoKetQua;
        try
        {
            if (!await _mqtt.GuiAsync(TopicCuaSet, TaoPayload(yeuCau.TenDangNhap), ct))
            {
                _logger.LogWarning(SuKienLog.LenhBiChan, "Gửi lệnh mở cửa thất bại vì mất kết nối broker");
                return new PhanHoiMoCua(KetQuaMoCua.MatKetNoi);
            }
            string ma = await cho.Task.WaitAsync(_choPhanHoi(), ct);
            dong.ThoiGianPhanHoi = DateTime.Now;
            dong.ThoiGianMs = (int)(dong.ThoiGianPhanHoi.Value - dong.ThoiGianGui).TotalMilliseconds;
            return DocPhanHoi(yeuCau, ma, dong.ThoiGianMs.Value);
        }
        catch (TimeoutException)
        {
            _logger.LogWarning(SuKienLog.LenhBiChan, "Cửa không phản hồi lệnh mở sau {Ms} ms, mở bằng vân tay hoặc PIN",
                (int)_choPhanHoi().TotalMilliseconds);
            return new PhanHoiMoCua(KetQuaMoCua.KhongPhanHoi);
        }
        finally
        {
            _mqtt.CoKetQuaCua -= KhiCoKetQua;
        }
    }

    private PhanHoiMoCua DocPhanHoi(YeuCauMoCua yeuCau, string ma, int ms)
    {
        var kq = QuyTacMoCua.TuMaEsp32(ma);
        if (kq == KetQuaMoCua.DaMo)
            _logger.LogInformation(SuKienLog.CuaMo, "Mở cửa cho {TenDangNhap} bằng {Nguon}, ESP32 trả {Kq} sau {Ms} ms",
                yeuCau.TenDangNhap, yeuCau.Nguon, ma, ms);
        else
            _logger.LogWarning(SuKienLog.LenhBiChan, "ESP32 từ chối mở cửa cho {TenDangNhap}: {Kq}", yeuCau.TenDangNhap, ma);
        return new PhanHoiMoCua(kq, ma);
    }

    private static string TaoPayload(string by) => JsonSerializer.Serialize(new
    {
        cmd = "OPEN",
        by,
        ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
    });

    private void BaoKetQua(YeuCauMoCua yeuCau, PhanHoiMoCua phanHoi) =>
        CoKetQuaMoCua?.Invoke(this, new SuKienMoCua(yeuCau, phanHoi));

    // Loi CSDL khong lam hong ket qua mo cua (cua da mo that); chi ghi log
    private async Task GhiCsdlAsync(YeuCauMoCua yeuCau, NhatKyLenh dong, PhanHoiMoCua phanHoi)
    {
        (dong.KetQua, dong.LyDo) = QuyTacMoCua.VaoNhatKy(phanHoi);
        try
        {
            await _nhatKy.GhiAsync(dong);
            if (TaoDongRaVao(yeuCau, phanHoi) is { } raVao) await _raVao.GhiAsync(raVao);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ghi lịch sử lệnh mở cửa vào CSDL thất bại, bỏ qua dòng này");
        }
    }

    // Chi ghi khi da mo (ESP32 xac nhan) hoac khong co quyen; loi ket noi chi nam trong nhat_ky_lenh
    private static LogRaVao? TaoDongRaVao(YeuCauMoCua yeuCau, PhanHoiMoCua phanHoi)
    {
        KetQuaRaVao? kq = phanHoi.KetQua switch
        {
            KetQuaMoCua.DaMo => KetQuaRaVao.Mo,
            KetQuaMoCua.KhongCoQuyen => KetQuaRaVao.TuChoi,
            _ => null,
        };
        if (kq is null) return null;
        return new LogRaVao
        {
            ThoiGian = DateTime.Now, NguoiDungId = yeuCau.NguoiDungId > 0 ? yeuCau.NguoiDungId : null, KetQua = kq.Value,
            DoGiong = yeuCau.DoGiong, CachMo = QuyTacMoCua.CachMoTheoNguon(yeuCau.Nguon),
        };
    }
}

// Thoi gian lay tu CauHinhMqtt.ChoPhanHoiMs va CauHinhNhanDien.ChoGiay (dang ky trong App.xaml.cs).
// Ca ba la ham de doc lai moi lan dung: sua appsettings.json khi app dang chay thi ap dung ngay.
// CheDoMock (muc DieuPhoi:CheDoMock trong appsettings.json): bat/tat den, quat van gui khi ESP32 offline, mien la con noi broker.
// Chi danh cho test khi chua co ESP32, khong anh huong den cua (van phai co ESP32 moi mo).
public sealed record DieuPhoiCauHinh(Func<TimeSpan> ChoPhanHoi, Func<TimeSpan> ChoGiuaHaiLan, Func<bool> CheDoMock);
