using SmartHome.Models;
using static SmartHome.Services.Voice.TrichXuatThucThe;

namespace SmartHome.Services.Voice;

public static partial class HieuLenh
{
    public static LenhGiongNoi? Hieu(string? cauNoi, LenhGiongNoi? dangHoi = null)
    {
        if (string.IsNullOrWhiteSpace(cauNoi)) return null;
        string cau = PhanTichYDinh.BoLoiGoi(ChuanHoa(cauNoi));
        if (cau.Length == 0 || cau.Length > 500) return null;
        string chuan = SuaHanhDong(cau);
        string[] tu = chuan.Split(' ');
        int soLenh = tu.Count(t => t is "bật" or "mở" or "tắt");

        if (soLenh > 0 && tu.Contains("cửa")) return new(HanhDongGiongNoi.TuChoiMoCua);
        if (soLenh == 0 && HoiCamBien(cau) is { } camBien) return camBien;
        if (PhanTichYDinh.DichTrangThai(chuan) is { } ten) return HoiTrangThai(ten);

        if (dangHoi?.HanhDong == HanhDongGiongNoi.ThieuPhong &&
            BoCumThua(cau) is "không ngủ" or "đèn không ngủ" or "ở không ngủ") return null;

        // Kiểm tra phủ định, điều kiện và nghi vấn trước cả câu trả lời rút gọn.
        if (PhanTichYDinh.CamDieuKhien(tu) || cauNoi.Contains('?'))
            return dangHoi != null && PhanTichYDinh.CoYHuy(cau) ? new(HanhDongGiongNoi.Huy) : null;
        if (soLenh > 1) return new(HanhDongGiongNoi.NhieuLenh);
        if (dangHoi != null && TraLoiNgan(cau, dangHoi) is { } dap) return dap;
        // "bật qua", "vượt qua" có thể là "tắt quạt" nghe sai: chỉ hỏi lại, không đoán hành động.
        if (dangHoi == null && TuDien.NgheGiongQuat.Contains(BoCumThua(chuan)))
            return new(HanhDongGiongNoi.ThieuHanhDong, ThietBi.Quat);
        if (soLenh == 0) return ThieuHanhDong(cau);
        if (PhanTichYDinh.CauDao(chuan) is { } dao) return HieuDich(MaHanhDong(dao.DongTu), dao.Ten);

        int viTri = Array.FindIndex(tu, t => t is "bật" or "mở" or "tắt");
        if (!PhanTichYDinh.LaLoiNho(tu, viTri)) return null;
        int dau = viTri + 1;
        if (dau < tu.Length && tu[dau] == "luôn") dau++;   // "tắt luôn cái quạt"
        return HieuDich(MaHanhDong(tu[viTri]), string.Join(" ", tu, dau, tu.Length - dau));
    }

    private static HanhDongGiongNoi MaHanhDong(string dongTu) =>
        dongTu == "tắt" ? HanhDongGiongNoi.Tat : HanhDongGiongNoi.Bat;

    private static LenhGiongNoi? ThieuHanhDong(string cau)
    {
        if (cau is "phòng khách tối quá" or "phòng ngủ tối quá" or "hành lang tối quá")
            cau = "đèn " + cau[..^" tối quá".Length];
        return HieuDich(HanhDongGiongNoi.ThieuHanhDong, cau);
    }
}
