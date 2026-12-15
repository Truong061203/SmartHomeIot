using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Doc lich su ra vao, nhat ky lenh, canh bao tu CSDL cho man Lich su (toi da 500 dong moi loai, moi nhat truoc)
public interface ILichSuService
{
    Task<IReadOnlyList<DongRaVao>> RaVaoAsync(BoLocLichSu loc);
    Task<IReadOnlyList<DongNhatKy>> NhatKyAsync(BoLocLichSu loc);
    Task<IReadOnlyList<CanhBao>> CanhBaoAsync(BoLocLichSu loc);
    Task<IReadOnlyList<NguoiLoc>> NguoiAsync();

    // id null = danh dau tat ca da xem
    Task DanhDauDaXemAsync(int? id);
}
