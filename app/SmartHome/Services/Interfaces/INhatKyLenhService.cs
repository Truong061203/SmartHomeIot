using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Ghi bang nhat_ky_lenh (lich su lenh thiet bi, cot thoi_gian_ms cho bao cao)
public interface INhatKyLenhService
{
    Task GhiAsync(NhatKyLenh dong);

    // Lenh ON/OFF thanh cong gan nhat cua tung den, quat
    Task<IReadOnlyList<LenhCuoi>> LenhCuoiThietBiAsync();

    // Cac lan mo cua thanh cong gan nhat (moi nhat truoc), cho the Cua o man Thiet bi
    Task<IReadOnlyList<LanMoCua>> MoCuaGanDayAsync(int soLuong);
}
