using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Doc lich su ra vao, nhat ky lenh, canh bao tu CSDL cho man Lich su (toi da 500 dong moi loai, moi nhat truoc)
public interface ILichSuService
{
    Task<IReadOnlyList<DongRaVao>> RaVaoAsync(BoLocLichSu loc);
    Task<IReadOnlyList<DongNhatKy>> NhatKyAsync(BoLocLichSu loc);
    Task<IReadOnlyList<CanhBao>> CanhBaoAsync(BoLocLichSu loc, IReadOnlyList<LoaiCanhBao> loaiThay);
    Task<IReadOnlyList<NguoiLoc>> NguoiAsync();

    Task DanhDauDaXemAsync(int id);

    // Chi danh dau cac loai nguoi bam duoc thay, de khong mat dau chua xem cua Admin
    Task DanhDauTatCaDaXemAsync(IReadOnlyList<LoaiCanhBao> loaiThay);
}
