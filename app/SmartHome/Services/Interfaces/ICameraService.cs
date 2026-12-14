using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Doc mot nguon hinh tai mot thoi diem. Chon nguon nao do IDanhSachCameraService quyet dinh.
public interface ICameraService : IAsyncDisposable
{
    TrangThaiCamera TrangThai { get; }

    // So khung doc duoc moi giay, 0 khi chua co hinh
    double FpsThucTe { get; }

    // Video test: dang phat toi dau
    TimeSpan ViTriVideo { get; }

    // Chay tren thread doc camera, mang Bgr duoc dung lai cho khung sau:
    // ben nghe chi duoc chep nhanh hoac bo qua, khong giu lai mang.
    event EventHandler<KhungHinh>? CoKhungHienThi;

    // Chay tren thread rieng, moi khung mot mang moi; ben nghe cham thi chi nhan khung moi nhat.
    event EventHandler<KhungHinh>? CoKhungNhanDien;

    event EventHandler<TrangThaiCamera>? TrangThaiThayDoi;

    void Bat(CameraNguon nguon);

    Task TatAsync();
}
