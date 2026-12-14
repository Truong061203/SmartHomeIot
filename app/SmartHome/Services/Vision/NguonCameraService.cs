using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using OpenCvSharp;
using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Vision;

public sealed class NguonCameraService : INguonCameraService
{
    private readonly ILogger<NguonCameraService> _logger;

    public NguonCameraService(ILogger<NguonCameraService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<WebcamTimThay> TimWebcam()
    {
        try
        {
            var ds = DirectShowWebcam.LietKe();
            _logger.LogInformation("Tìm webcam trên máy: thấy {SoLuong} webcam", ds.Count);
            return ds;
        }
        catch (COMException ex)
        {
            _logger.LogWarning(ex, "Tìm webcam thất bại vì lỗi DirectShow, coi như không có webcam");
            return [];
        }
    }

    public IReadOnlyList<DoPhanGiai> LayDoPhanGiai(string duongDanThietBi)
    {
        try
        {
            return DirectShowWebcam.LayDoPhanGiai(duongDanThietBi);
        }
        catch (COMException ex)
        {
            _logger.LogWarning(ex, "Đọc độ phân giải webcam thất bại, để webcam tự chọn");
            return [];
        }
    }

    public ThongTinFile? DocFile(string duongDan, LoaiNguonCamera loai)
    {
        if (!File.Exists(duongDan)) return null;
        if (loai == LoaiNguonCamera.Anh)
        {
            using var anh = Cv2.ImRead(duongDan);
            return anh.Empty() ? null : new ThongTinFile(anh.Width, anh.Height, 0, TimeSpan.Zero);
        }

        using var video = new VideoCapture(duongDan);
        if (!video.IsOpened()) return null;
        double fps = video.Fps > 0 ? video.Fps : 25;
        var thoiLuong = TimeSpan.FromSeconds(video.FrameCount / fps);
        return new ThongTinFile(video.FrameWidth, video.FrameHeight, fps, thoiLuong);
    }

    // Webcam doi so thu tu khi cam/rut: tim lai theo dinh danh thiet bi; null khi webcam khong con tren may
    internal static int? TimChiSo(string duongDanThietBi) =>
        DirectShowWebcam.LietKe().FirstOrDefault(w => w.DuongDan == duongDanThietBi)?.ChiSo;
}
