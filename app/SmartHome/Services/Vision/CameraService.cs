using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenCvSharp;
using SmartHome.Helpers;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Vision;

// Doc mot nguon hinh tren thread rieng, chi phat ra theo nhip FpsHienThi / FpsNhanDien.
// Mat hinh thi tu mo lai. Cach mo tung loai nguon o CameraService.Nguon.cs.
public sealed partial class CameraService : ICameraService
{
    private static readonly TimeSpan ChoMoLai = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan MatHinhSau = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan NghiKhiDocHong = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan ChoThreadDung = TimeSpan.FromSeconds(5);

    private readonly CauHinhCamera _cauHinh;
    private readonly ILogger<CameraService> _logger;
    private readonly Stopwatch _thoiGianMat = new();
    private CancellationTokenSource? _huy;
    private Thread? _thread;
    private byte[] _bufferHienThi = [];
    private int _soLanThu;
    private CameraNguon _nguon = new();
    private double _fpsThucTe;
    private double _viTriVideoMs;

    public CameraService(IOptions<CauHinhCamera> cauHinh, ILogger<CameraService> logger)
    {
        _cauHinh = cauHinh.Value;
        _logger = logger;
    }

    public TrangThaiCamera TrangThai { get; private set; } = TrangThaiCamera.DaTat;

    public double FpsThucTe => Volatile.Read(ref _fpsThucTe);

    public TimeSpan ViTriVideo => TimeSpan.FromMilliseconds(Volatile.Read(ref _viTriVideoMs));

    public event EventHandler<KhungHinh>? CoKhungHienThi;
    public event EventHandler<KhungHinh>? CoKhungNhanDien;
    public event EventHandler<TrangThaiCamera>? TrangThaiThayDoi;

    public void Bat(CameraNguon nguon)
    {
        if (_thread != null) return;
        _nguon = nguon;
        _huy = new CancellationTokenSource();
        var token = _huy.Token;
        _thread = new Thread(() => VongDoc(token)) { IsBackground = true, Name = "Doc camera" };
        DatTrangThai(TrangThaiCamera.DangMo);
        _thread.Start();
    }

    public async Task TatAsync()
    {
        if (_thread is null || _huy is null) return;
        var thread = _thread;
        var huy = _huy;
        _thread = null;
        _huy = null;

        await huy.CancelAsync();
        bool daDung = await Task.Run(() => thread.Join(ChoThreadDung));
        if (daDung)
        {
            huy.Dispose();
        }
        else
        {
            _logger.LogWarning("Tắt camera: thread đọc chưa dừng sau {Giay} s, để nó tự thoát", ChoThreadDung.TotalSeconds);
        }
        Volatile.Write(ref _fpsThucTe, 0);
        DatTrangThai(TrangThaiCamera.DaTat);
        _logger.LogInformation(SuKienLog.CameraTat, "Đã tắt camera {Ten}", _nguon.Ten);
    }

    public async ValueTask DisposeAsync() => await TatAsync();

    private void VongDoc(CancellationToken token)
    {
        using var nhanDien = new KhungMoiNhat(khung => CoKhungNhanDien?.Invoke(this, khung), _logger);
        while (!token.IsCancellationRequested)
        {
            try
            {
                MoVaDoc(nhanDien, token);
            }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested) return;
                BaoMatHinh("lỗi khi mở hoặc đọc nguồn hình", ex);
            }
            token.WaitHandle.WaitOne(ChoMoLai);
        }
    }

    // doc: lay khung tiep theo vao "khung" (file test tu cho dung nhip trong doc)
    private void DocCacKhung(Mat khung, Func<KetQuaDoc> doc, double fpsNguon, KhungMoiNhat nhanDien, CancellationToken token)
    {
        var lichHienThi = new LichKhung(_cauHinh.FpsHienThi);
        var lichNhanDien = new LichKhung(_cauHinh.FpsNhanDien);
        var dongHo = Stopwatch.StartNew();
        var demFps = new DemFps();
        TimeSpan? docHongTu = null;

        while (!token.IsCancellationRequested)
        {
            var ketQua = doc();
            if (ketQua == KetQuaDoc.HetVideo) continue;
            if (ketQua == KetQuaDoc.MatThietBi)
            {
                Volatile.Write(ref _fpsThucTe, 0);
                BaoMatHinh("webcam đã bị rút khỏi máy");
                return;
            }
            if (ketQua == KetQuaDoc.Hong)
            {
                docHongTu ??= dongHo.Elapsed;
                if (dongHo.Elapsed - docHongTu > MatHinhSau)
                {
                    Volatile.Write(ref _fpsThucTe, 0);
                    BaoMatHinh("đọc hỏng liên tục");
                    return;
                }
                token.WaitHandle.WaitOne(NghiKhiDocHong);
                continue;
            }

            docHongTu = null;
            if (TrangThai != TrangThaiCamera.CoHinh) BaoCoHinh(khung, fpsNguon);

            var bayGio = dongHo.Elapsed;
            if (demFps.Dem(bayGio) is double fps) Volatile.Write(ref _fpsThucTe, fps);
            if (CoKhungHienThi != null && lichHienThi.DenLuot(bayGio)) PhatHienThi(khung);
            if (CoKhungNhanDien != null && lichNhanDien.DenLuot(bayGio)) nhanDien.Dat(ChepKhung(khung, null));
        }
    }

    // Dung lai mot mang cho nhanh hien thi: 1280x720 la 2,7 MB/khung, tao moi 30 lan/giay se lam GC giat hinh
    private void PhatHienThi(Mat khung)
    {
        var hienThi = ChepKhung(khung, _bufferHienThi);
        _bufferHienThi = hienThi.Bgr;
        CoKhungHienThi?.Invoke(this, hienThi);
    }

    private static KhungHinh ChepKhung(Mat khung, byte[]? dich)
    {
        int soByte = khung.Rows * khung.Cols * khung.ElemSize();
        if (dich is null || dich.Length != soByte) dich = new byte[soByte];

        if (khung.IsContinuous())
        {
            Marshal.Copy(khung.Data, dich, 0, soByte);
        }
        else
        {
            using var lienTuc = khung.Clone();
            Marshal.Copy(lienTuc.Data, dich, 0, soByte);
        }
        return new KhungHinh(dich, khung.Cols, khung.Rows);
    }

    private void BaoCoHinh(Mat khung, double fpsNguon)
    {
        bool moLai = TrangThai == TrangThaiCamera.MatHinh;
        DatTrangThai(TrangThaiCamera.CoHinh);
        if (moLai)
        {
            _logger.LogInformation(SuKienLog.CameraCoHinhLai, "Camera {Ten} có hình lại sau {Giay:0.0} s, {SoLan} lần thử",
                _nguon.Ten, _thoiGianMat.Elapsed.TotalSeconds, _soLanThu);
        }
        else
        {
            _logger.LogInformation(SuKienLog.CameraMo, "Mở camera {Ten} ({Loai} {Nguon}): có hình {Rong}x{Cao}, nguồn báo {Fps} khung/giây",
                _nguon.Ten, _nguon.Loai, _nguon.Nguon, khung.Cols, khung.Rows, fpsNguon);
        }
        bool sai = _nguon.Loai == LoaiNguonCamera.Webcam && (khung.Cols != RongXin || khung.Rows != CaoXin);
        if (sai)
        {
            _logger.LogWarning("Webcam không hỗ trợ {RongXin}x{CaoXin}, đang chạy {Rong}x{Cao}", RongXin, CaoXin, khung.Cols, khung.Rows);
        }
        _soLanThu = 0;
    }

    private void BaoMatHinh(string lyDo, Exception? loi = null)
    {
        _soLanThu++;
        if (TrangThai == TrangThaiCamera.MatHinh)
        {
            _logger.LogDebug(loi, "Mở lại camera lần {Lan}: chưa được ({LyDo})", _soLanThu, lyDo);
            return;
        }
        _thoiGianMat.Restart();
        _soLanThu = 1;
        DatTrangThai(TrangThaiCamera.MatHinh);
        _logger.LogWarning(SuKienLog.CameraMatHinh, loi, "Camera {Ten} mất hình: {LyDo}, thử mở lại sau {Giay} s",
            _nguon.Ten, lyDo, ChoMoLai.TotalSeconds);
    }

    private void DatTrangThai(TrangThaiCamera moi)
    {
        if (TrangThai == moi) return;
        TrangThai = moi;
        TrangThaiThayDoi?.Invoke(this, moi);
    }
}
