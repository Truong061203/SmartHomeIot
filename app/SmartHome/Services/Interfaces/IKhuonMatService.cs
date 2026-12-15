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

    // Mau khuon mat cua cac thanh vien dang hoat dong, dung de so khop. Doc tu moi thread duoc.
    IReadOnlyList<MauKhuonMat> CacMau { get; }

    // Duong dan anh dai dien (01.jpg) cua nguoi nay; null khi chua co anh
    string? DuongDanAnhDaiDien(string tenDangNhap);

    // Doc lai mau tu CSDL; goi luc mo app va sau moi lan doi thanh vien hoac anh dang ky
    Task NapMauAsync();
}
