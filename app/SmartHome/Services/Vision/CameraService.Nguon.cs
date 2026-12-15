using OpenCvSharp;
using SmartHome.Models;

namespace SmartHome.Services.Vision;

internal enum KetQuaDoc
{
    CoKhung,
    Hong,
    // File video da het, khong tinh la mat hinh
    HetVideo,
    // Webcam da bi rut khoi may
    MatThietBi,
}

// Hoi Windows moi 2 giay xem webcam con trong danh sach thiet bi khong.
internal sealed class KiemTraWebcamConCam
{
    private static readonly TimeSpan Nhip = TimeSpan.FromSeconds(2);

    private readonly string? _duongDan;
    private readonly System.Diagnostics.Stopwatch _dongHo = System.Diagnostics.Stopwatch.StartNew();

    public KiemTraWebcamConCam(string? duongDan)
    {
        _duongDan = duongDan;
    }

    public bool ConCam()
    {
        if (string.IsNullOrEmpty(_duongDan) || _dongHo.Elapsed < Nhip) return true;
        _dongHo.Restart();
        return NguonCameraService.TimChiSo(_duongDan) != null;
    }
}

// Mo tung loai nguon: webcam USB, video test, anh test.
public sealed partial class CameraService
{
    // Anh dung yen nen phat cham, du cho xem truoc va nhan dien
    private const double FpsAnh = 5;

    private int RongXin => _nguon.Rong ?? _cauHinh.Rong;

    private int CaoXin => _nguon.Cao ?? _cauHinh.Cao;

    private void MoVaDoc(KhungMoiNhat nhanDien, CancellationToken token)
    {
        switch (_nguon.Loai)
        {
            case LoaiNguonCamera.Video:
                DocVideo(nhanDien, token);
                break;
            case LoaiNguonCamera.Anh:
                DocAnh(nhanDien, token);
                break;
            default:
                DocWebcam(nhanDien, token);
                break;
        }
    }

    private void DocWebcam(KhungMoiNhat nhanDien, CancellationToken token)
    {
        int? chiSo = TimChiSoWebcam();
        if (chiSo is null)
        {
            BaoMatHinh("không thấy webcam trên máy");
            return;
        }
        // DirectShow mo webcam tren Windows nhanh hon cach mac dinh
        using var camera = MoWebcam(chiSo.Value);
        if (camera is null)
        {
            BaoMatHinh("không mở được webcam");
            return;
        }
        using var khung = new Mat();
        var kiemTra = new KiemTraWebcamConCam(_nguon.DuongDanThietBi);
        DocCacKhung(khung, () =>
        {
            // Rut webcam ra, driver van tra khung den/dung hinh: phai tu hoi Windows webcam con khong
            if (!kiemTra.ConCam()) return KetQuaDoc.MatThietBi;
            return camera.Read(khung) && !khung.Empty() ? KetQuaDoc.CoKhung : KetQuaDoc.Hong;
        }, camera.Fps, nhanDien, token);
    }

    // Khoa chung voi liet ke DirectShow: mo webcam dong thoi voi Do lai camera tung lam app sap
    private VideoCapture? MoWebcam(int chiSo)
    {
        lock (DirectShowWebcam.Khoa)
        {
            var camera = new VideoCapture(chiSo, VideoCaptureAPIs.DSHOW);
            if (!camera.IsOpened())
            {
                camera.Dispose();
                return null;
            }
            DatDinhDang(camera);
            return camera;
        }
    }

    // Windows danh so lai webcam khi cam/rut: co dinh danh thiet bi thi tim lai so thu tu moi lan mo
    private int? TimChiSoWebcam()
    {
        if (!string.IsNullOrEmpty(_nguon.DuongDanThietBi)) return NguonCameraService.TimChiSo(_nguon.DuongDanThietBi);
        return int.TryParse(_nguon.Nguon, out int so) ? so : null;
    }

    private void DatDinhDang(VideoCapture camera)
    {
        camera.Set(VideoCaptureProperties.FrameWidth, RongXin);
        camera.Set(VideoCaptureProperties.FrameHeight, CaoXin);
        // MJPG phai dat SAU kich thuoc va khong Set gi them: dat lai co/FPS lam webcam quay ve
        // hinh khong nen, 1280x720 chi con ~10 khung/giay.
        if (_cauHinh.DungMjpg)
        {
            camera.Set(VideoCaptureProperties.FourCC, VideoWriter.FourCC('M', 'J', 'P', 'G'));
        }
    }

    private void DocVideo(KhungMoiNhat nhanDien, CancellationToken token)
    {
        using var video = new VideoCapture(_nguon.Nguon);
        if (!video.IsOpened())
        {
            BaoMatHinh("không mở được file video");
            return;
        }
        double fps = video.Fps > 0 ? video.Fps : 25;
        var nhip = TimeSpan.FromSeconds(1 / fps);
        bool daCoKhung = false;
        using var khung = new Mat();

        KetQuaDoc Doc()
        {
            // File doc nhanh hon thoi gian that: cho giua cac khung nhu dang phat video
            token.WaitHandle.WaitOne(nhip);
            if (video.Read(khung) && !khung.Empty())
            {
                daCoKhung = true;
                Volatile.Write(ref _viTriVideoMs, video.PosMsec);
                return KetQuaDoc.CoKhung;
            }
            if (!daCoKhung) return KetQuaDoc.Hong;
            if (_nguon.LapLai) video.Set(VideoCaptureProperties.PosFrames, 0);
            return KetQuaDoc.HetVideo;
        }

        DocCacKhung(khung, Doc, fps, nhanDien, token);
    }

    private void DocAnh(KhungMoiNhat nhanDien, CancellationToken token)
    {
        using var anh = Cv2.ImRead(_nguon.Nguon);
        if (anh.Empty())
        {
            BaoMatHinh("không đọc được file ảnh");
            return;
        }
        var nhip = TimeSpan.FromSeconds(1 / FpsAnh);
        DocCacKhung(anh, () =>
        {
            token.WaitHandle.WaitOne(nhip);
            return KetQuaDoc.CoKhung;
        }, FpsAnh, nhanDien, token);
    }
}
