using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Ghi lich su ra vao va canh bao vao CSDL, doc lai cac su kien gan day cho Kiosk
public interface IRaVaoService
{
    // Ghi mot canh bao NguoiLa va mot dong log_ra_vao TuChoi, khong luu anh
    Task GhiNguoiLaAsync(float doGiong);

    // Ghi mot dong log_ra_vao (mo cua, tu choi thanh vien khong co quyen)
    Task GhiAsync(LogRaVao dong);

    // Ghi canh bao khac nguoi la (gas, dot nhap, offline)
    Task GhiCanhBaoAsync(CanhBao canhBao);

    Task<IReadOnlyList<SuKienGanDay>> GanDayAsync(int soDong);

    // Bao khi co dong moi duoc ghi (goi tu thread nen)
    event EventHandler? CoSuKienMoi;

    // Bao rieng khi vua ghi canh bao NguoiLa (Blynk gui event bao_dong; goi tu thread nen)
    event EventHandler? CoNguoiLa;
}
