using SmartHome.Models;

namespace SmartHome.Services.Security;

// Ma trang dung cho menu va kiem quyen
public static class MaTrang
{
    public const string TongQuan = "tong_quan";
    public const string ThietBiCua = "thiet_bi_cua";
    public const string Camera = "camera";
    public const string ThanhVien = "thanh_vien";
    public const string GiongNoi = "giong_noi";
    public const string LichSu = "lich_su";
    public const string KetNoi = "ket_noi";
    public const string CaiDat = "cai_dat";
}

// Bang quyen theo vai tro (app-plan muc 1.6). Thuan, khong goi DB hay UI.
public static class PhanQuyen
{
    private static readonly HashSet<string> TrangThanhVien =
        [MaTrang.TongQuan, MaTrang.ThietBiCua, MaTrang.GiongNoi, MaTrang.LichSu];

    private static readonly HashSet<string> TrangKhach =
        [MaTrang.TongQuan, MaTrang.ThietBiCua];

    public static bool ThayMenu(VaiTro vaiTro, string maTrang) => vaiTro switch
    {
        VaiTro.Admin => true,
        VaiTro.ThanhVien => TrangThanhVien.Contains(maTrang),
        _ => TrangKhach.Contains(maTrang),
    };

    public static bool DuocDieuKhien(VaiTro vaiTro, ThietBi thietBi) => vaiTro switch
    {
        VaiTro.Admin or VaiTro.ThanhVien => true,
        _ => thietBi != ThietBi.Cua, // Khach: bat tat den, quat; khong mo cua
    };

    public static bool DuocMoCuaTuApp(VaiTro vaiTro) => DuocDieuKhien(vaiTro, ThietBi.Cua);

    // Khach khong thay canh bao; Thanh vien chi thay gas va ESP32 offline
    public static bool ThayCanhBao(VaiTro vaiTro, LoaiCanhBao loai) => vaiTro switch
    {
        VaiTro.Admin => true,
        VaiTro.ThanhVien => loai is LoaiCanhBao.Gas or LoaiCanhBao.Offline,
        _ => false,
    };

    public static IReadOnlyList<LoaiCanhBao> LoaiCanhBaoThay(VaiTro vaiTro) =>
        Enum.GetValues<LoaiCanhBao>().Where(l => ThayCanhBao(vaiTro, l)).ToList();

    public static bool XemLichSuTatCa(VaiTro vaiTro) => vaiTro == VaiTro.Admin;
}
