using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Danh sach camera trong data/settings.json va camera nao dang chay (chi mot nguon mot luc).
public interface IDanhSachCameraService
{
    IReadOnlyList<CameraNguon> DanhSach { get; }

    // Co the phat tu thread camera
    event EventHandler? ThayDoi;

    TrangThaiCamera TrangThaiCua(CameraNguon camera);

    double FpsCua(CameraNguon camera);

    // Bat nguon nay, nguon dang chay tu tat
    Task BatAsync(CameraNguon camera);

    Task TatAsync(CameraNguon camera);

    // Camera moi o trang thai Da tat
    void Them(CameraNguon camera);

    // Chep thong tin tu "moi" sang camera; camera dang chay thi khoi dong lai
    Task SuaAsync(CameraNguon camera, CameraNguon moi);

    // false khi camera dang bat (phai tat truoc)
    bool Xoa(CameraNguon camera, out int viTri);

    void HoanTacXoa(CameraNguon camera, int viTri);
}
