using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Cau noi Blynk cloud: day trang thai nha len dashboard, nhan lenh tu dien thoai (qua bo dieu phoi, nguon Remote)
public interface IBlynkService
{
    bool CoToken { get; }

    bool DaKetNoi { get; }

    // Ly do chua ket noi (token sai, mat Internet); null khi on hoac chua co token
    string? Loi { get; }

    // Bao khi CoToken, DaKetNoi hoac Loi doi (goi tu thread nen)
    event EventHandler? TrangThaiDoi;

    // Thu token (chua luu) bang mot lan doc V0
    Task<KetQuaBlynk> KiemTraAsync(string token, CancellationToken ct = default);

    // Ma hoa DPAPI roi ghi settings.json; null hoac rong = xoa token. Dich vu doi sang token moi ngay
    void LuuToken(string? token);
}
