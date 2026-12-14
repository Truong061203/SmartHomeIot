using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Do webcam tren may, muc do phan giai webcam ho tro, doc thong tin file test.
public interface INguonCameraService
{
    IReadOnlyList<WebcamTimThay> TimWebcam();

    // Rong khi khong doc duoc
    IReadOnlyList<DoPhanGiai> LayDoPhanGiai(string duongDanThietBi);

    // null khi khong doc duoc file
    ThongTinFile? DocFile(string duongDan, LoaiNguonCamera loai);
}
