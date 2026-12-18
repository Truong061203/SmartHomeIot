using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Dang ky anh khuon mat: xet anh, doc anh tu file, luu anh + embedding vao data/faces va CSDL.
// Giu san danh sach mau trong bo nho cho nhan dien.
public interface IKhuonMatService
{
    // Tim mat va lay embedding; ton CPU, goi tu Task.Run
    KetQuaChupMat KiemTra(KhungHinh khung);

    // Doc file anh (jpg, png...) thanh khung BGR; null khi khong doc duoc
    KhungHinh? DocFile(string duongDan);

    // Thay toan bo anh cu cua nguoi nay bang anh moi (1 anh)
    Task LuuAsync(int nguoiDungId, string tenDangNhap, IReadOnlyList<AnhMatDangKy> cacAnh);

    // Nguoi dang dung truoc camera la ai, chi xet thanh vien dang hoat dong. Goi tu moi thread duoc.
    KetQuaSoKhop ChonNguoi(float[] embedding);

    // Thanh vien dang hoat dong bi ngung nhan dien vi trung mat: Id -> mau cua nguoi trung
    IReadOnlyDictionary<int, MauKhuonMat> CacNguoiTrung { get; }

    // Nguoi khac da dang ky mat nay, tinh ca tai khoan dang bi khoa; khong co thi null
    MauKhuonMat? TimTrung(float[] embedding, int boQuaId);

    // Duong dan anh dai dien (01.jpg) cua nguoi nay; null khi chua co anh
    string? DuongDanAnhDaiDien(string tenDangNhap);

    // Doc lai mau tu CSDL; goi luc mo app va sau moi lan doi thanh vien, anh dang ky hoac nguong
    Task NapMauAsync();
}
