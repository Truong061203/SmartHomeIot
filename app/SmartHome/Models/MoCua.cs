namespace SmartHome.Models;

// Ket qua mot lan xin mo cua qua bo dieu phoi. DangGui chi dung cho su kien bao Kiosk "Dang mo cua...".
public enum KetQuaMoCua { DangGui, DaMo, KhongCoQuyen, ChoLai, DangBan, MatKetNoi, KhongPhanHoi, Esp32TuChoi }

// Ai xin mo, tu dau. TenDangNhap di vao truong "by" cua payload (a-z0-9_). DoGiong chi co khi Nguon = Face.
public sealed record YeuCauMoCua(int NguoiDungId, string TenDangNhap, bool DuocMoCua, NguonLenh Nguon)
{
    public string HoTen { get; init; } = "";
    public double? DoGiong { get; init; }
}

// MaEsp32: ma kq ESP32 tra ve (KHOA_TAM, TRE...) khi bi tu choi
public sealed record PhanHoiMoCua(KetQuaMoCua KetQua, string? MaEsp32 = null);

public sealed record SuKienMoCua(YeuCauMoCua YeuCau, PhanHoiMoCua PhanHoi);
