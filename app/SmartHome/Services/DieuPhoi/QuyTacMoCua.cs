using SmartHome.Models;

namespace SmartHome.Services.DieuPhoi;

// Quy tac mo cua thuan (khong goi MQTT, DB) de test duoc
public static class QuyTacMoCua
{
    // Firmware cat truong "by" con 24 ky tu khi tra ket qua
    public const int DoDaiByToiDa = 24;

    // Thu tu: quyen -> cho giua hai lan mo bang mat -> ket noi. null = duoc gui.
    public static KetQuaMoCua? KiemTraTruocKhiGui(YeuCauMoCua yeuCau, bool trongThoiGianCho, bool coKetNoi)
    {
        if (!yeuCau.DuocMoCua) return KetQuaMoCua.KhongCoQuyen;
        if (yeuCau.Nguon == NguonLenh.Face && trongThoiGianCho) return KetQuaMoCua.ChoLai;
        if (!coKetNoi) return KetQuaMoCua.MatKetNoi;
        return null;
    }

    // OK: vua mo; DANG_MO: cua dang mo san, coi nhu da mo. Ma khac: ESP32 tu choi.
    public static KetQuaMoCua TuMaEsp32(string kq) =>
        kq is "OK" or "DANG_MO" ? KetQuaMoCua.DaMo : KetQuaMoCua.Esp32TuChoi;

    public static bool LaPhanHoiCua(string byDaGui, string byNhan) =>
        byNhan == (byDaGui.Length > DoDaiByToiDa ? byDaGui[..DoDaiByToiDa] : byDaGui);

    // Dong nhat_ky_lenh: KetQuaLenh va LyDo theo ket qua mo cua
    public static (KetQuaLenh KetQua, string? LyDo) VaoNhatKy(PhanHoiMoCua phanHoi) => phanHoi.KetQua switch
    {
        KetQuaMoCua.DaMo => (KetQuaLenh.Ok, null),
        KetQuaMoCua.KhongCoQuyen => (KetQuaLenh.Chan, "KHONG_QUYEN"),
        KetQuaMoCua.MatKetNoi => (KetQuaLenh.Chan, "MAT_KET_NOI"),
        KetQuaMoCua.Esp32TuChoi => (KetQuaLenh.Chan, phanHoi.MaEsp32),
        KetQuaMoCua.KhongPhanHoi => (KetQuaLenh.KhongPhanHoi, null),
        _ => (KetQuaLenh.Loi, phanHoi.KetQua.ToString()),
    };

    public static CachMo CachMoTheoNguon(NguonLenh nguon) => nguon switch
    {
        NguonLenh.Face => CachMo.Face,
        NguonLenh.Remote => CachMo.Remote,
        _ => CachMo.App,
    };
}
