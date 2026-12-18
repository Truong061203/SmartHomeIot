using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Vision;

// Nghe CoKhungNhanDien cua camera chinh suot luc app chay (dong Kiosk van nhan dien).
// Lay mat lon nhat du lon, lay embedding, so voi mau thanh vien, dem khung lien tiep (TheoDoiNhanDien).
// NhanRa (moi lan dung truoc camera mot lan) thi xin mo cua qua bo dieu phoi, chay nen.
public sealed class NhanDienService : INhanDienService, IHostedService
{
    private static readonly TimeSpan HetFpsSau = TimeSpan.FromSeconds(2);

    private readonly ICameraService _camera;
    private readonly IPhatHienMatService _timMat;
    private readonly IEmbeddingService _embedding;
    private readonly IKhuonMatService _khuonMat;
    private readonly IRaVaoService _raVao;
    private readonly IDieuPhoiService _dieuPhoi;
    private readonly CauHinhNhanDien _cauHinh;
    private readonly ILogger<NhanDienService> _logger;
    private readonly TheoDoiNhanDien _theoDoi;
    private readonly Stopwatch _dongHo = Stopwatch.StartNew();
    private readonly DemFps _demFps = new();
    private double _fpsXuLy;
    private TimeSpan _lanCuoi;
    // Nguoi da ghi log trong lan dung truoc camera nay (-1 = nguoi la); xoa khi khong con mat
    private int? _daGhiLog;
    // Rieng voi _daGhiLog: dang nhan ra ma chen vai khung khong chac thi khong xin mo cua lai
    private bool _daGhiKhongChac;
    // Lan cuoi ghi nguoi la vao CSDL; trong ChoGiay giay khong ghi them (mot nguoi dung lau truoc camera)
    private TimeSpan? _lanGhiNguoiLa;

    public NhanDienService(ICameraService camera, IPhatHienMatService timMat, IEmbeddingService embedding,
        IKhuonMatService khuonMat, IRaVaoService raVao, IDieuPhoiService dieuPhoi, IOptions<CauHinhNhanDien> cauHinh,
        ILogger<NhanDienService> logger)
    {
        _dieuPhoi = dieuPhoi;
        _raVao = raVao;
        _camera = camera;
        _timMat = timMat;
        _embedding = embedding;
        _khuonMat = khuonMat;
        _cauHinh = cauHinh.Value;
        _logger = logger;
        _theoDoi = new TheoDoiNhanDien(_cauHinh.SoKhungLienTiep, _cauHinh.SoKhungNguoiLa);
    }

    public bool SanSang => _timMat.SanSang;

    public double FpsXuLy => _dongHo.Elapsed - _lanCuoi > HetFpsSau ? 0 : Volatile.Read(ref _fpsXuLy);

    public event EventHandler<KetQuaNhanDien>? CoKetQua;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!SanSang)
        {
            _logger.LogWarning("Nhận diện khuôn mặt không chạy vì chưa nạp được model, camera vẫn xem được");
            return;
        }
        if (!_embedding.SanSang)
            _logger.LogWarning("Lấy embedding không chạy vì chưa nạp được model, chỉ tìm mặt");
        await NapMauLanDauAsync();
        _camera.CoKhungNhanDien += KhiCoKhung;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _camera.CoKhungNhanDien -= KhiCoKhung;
        return Task.CompletedTask;
    }

    // Loi CSDL luc mo app khong lam dung app; chua co mau thi moi mat deu la nguoi la
    private async Task NapMauLanDauAsync()
    {
        try
        {
            await _khuonMat.NapMauAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nạp mẫu khuôn mặt thất bại, chưa nhận ra được ai đến khi nạp lại");
        }
    }

    // Chay tren thread giao khung nhan dien; loi da duoc KhungMoiNhat bat va ghi log
    private void KhiCoKhung(object? sender, KhungHinh khung)
    {
        var cacMat = _timMat.Tim(khung);
        var matChinh = cacMat
            .Where(m => m.CanhNho >= _cauHinh.MatNhoNhatPx)
            .MaxBy(m => m.Rong * m.Cao);

        float[]? embedding = matChinh != null && _embedding.SanSang ? _embedding.Lay(khung, matChinh) : null;
        _theoDoi.SoKhungLienTiep = _cauHinh.SoKhungLienTiep;
        var soKhop = embedding is null ? null : _khuonMat.ChonNguoi(embedding);
        var trangThai = _theoDoi.CapNhat(soKhop);
        GhiLogKhiDoiTrangThai(trangThai, soKhop);

        _lanCuoi = _dongHo.Elapsed;
        if (_demFps.Dem(_lanCuoi) is double fps) Volatile.Write(ref _fpsXuLy, fps);

        CoKetQua?.Invoke(this, new KetQuaNhanDien(matChinh, cacMat.Count, khung.Rong, khung.Cao, embedding)
        {
            SoKhop = soKhop,
            TrangThai = trangThai,
        });
    }

    // Moi lan nguoi dung dung truoc camera chi ghi mot dong; khong ghi embedding
    private void GhiLogKhiDoiTrangThai(TrangThaiNhanDien trangThai, KetQuaSoKhop? soKhop)
    {
        if (trangThai == TrangThaiNhanDien.KhongCoMat) (_daGhiLog, _daGhiKhongChac) = (null, false);
        if (soKhop is null) return;
        if (trangThai is TrangThaiNhanDien.SatNguoiKhac or TrangThaiNhanDien.TrungHoSo) GhiKhongChac(soKhop);
        if ( trangThai is not (TrangThaiNhanDien.NhanRa or TrangThaiNhanDien.NguoiLa)) return;

        int ai = trangThai == TrangThaiNhanDien.NhanRa ? soKhop.NguoiDungId ?? -1 : -1;
        if (_daGhiLog == ai) return;
        _daGhiLog = ai;
        if (trangThai == TrangThaiNhanDien.NhanRa)
        {
            _logger.LogInformation(SuKienLog.NhanRa, "Nhận ra {TenDangNhap}, độ giống {DoGiong:F2}",
                soKhop.TenDangNhap, soKhop.DoGiong);
            _ = XinMoCuaAsync(soKhop);
        }
        else
            GhiNguoiLa(soKhop.DoGiong);
    }

    // Chi ghi log: day la thanh vien, khong ghi nguoi la va khong canh bao Blynk
    private void GhiKhongChac(KetQuaSoKhop soKhop)
    {
        if (_daGhiKhongChac) return;
        _daGhiKhongChac = true;
        _logger.LogWarning(SuKienLog.KhongChacLaAi,
            "Không chọn ai, không mở cửa vì {LyDo}; giống nhất {TenDangNhap}, độ giống {DoGiong:F2}",
            soKhop.LyDo == LyDoKhongChon.TrungHoSo ? "mặt đang trùng với tài khoản khác" : "hai thành viên điểm sát nhau",
            soKhop.TenDangNhap, soKhop.DoGiong);
    }

    // Chay nen, khong chan thread nhan dien; ket qua bao Kiosk qua su kien cua bo dieu phoi
    private async Task XinMoCuaAsync(KetQuaSoKhop soKhop)
    {
        if (soKhop.NguoiDungId is not int id || soKhop.TenDangNhap is null) return;
        var yeuCau = new YeuCauMoCua(id, soKhop.TenDangNhap, soKhop.DuocMoCua, NguonLenh.Face)
        {
            HoTen = soKhop.HoTen ?? soKhop.TenDangNhap,
            DoGiong = soKhop.DoGiong,
        };
        try
        {
            await _dieuPhoi.MoCuaAsync(yeuCau);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Xin mở cửa cho {TenDangNhap} thất bại, bỏ qua lần này", soKhop.TenDangNhap);
        }
    }

    private void GhiNguoiLa(float doGiong)
    {
        var bayGio = _dongHo.Elapsed;
        if (_lanGhiNguoiLa is { } lanTruoc && bayGio - lanTruoc < TimeSpan.FromSeconds(_cauHinh.ChoGiay)) return;
        _lanGhiNguoiLa = bayGio;
        _logger.LogWarning(SuKienLog.NguoiLa, "Người lạ trước camera {SoKhung} khung liên tiếp, gần nhất {DoGiong:F2}",
            _cauHinh.SoKhungNguoiLa, doGiong);
        _ = GhiNguoiLaVaoCsdlAsync(doGiong);
    }

    // Chay nen, khong chan thread nhan dien; loi CSDL chi ghi log
    private async Task GhiNguoiLaVaoCsdlAsync(float doGiong)
    {
        try
        {
            await _raVao.GhiNguoiLaAsync(doGiong);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ghi người lạ vào CSDL thất bại, bỏ qua lần này");
        }
    }
}
