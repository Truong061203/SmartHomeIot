namespace SmartHome.Models;

// home/cua/state (retained): MO / DONG. KhongRo khi chua nhan duoc hoac mat ket noi.
public enum TrangThaiCua { KhongRo, Mo, Dong }

// home/cua/ketqua: {"by":"...","kq":"OK|TRE|KHOA_TAM|CHUA_CO_GIO|THIEU_TS|DANG_MO|LENH_SAI"}
public sealed record KetQuaCuaEsp32(string By, string Kq);
