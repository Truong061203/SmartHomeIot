using System.Text.RegularExpressions;
using SmartHome.Models;
using static SmartHome.Services.Voice.TrichXuatThucThe;

namespace SmartHome.Services.Voice;

public static partial class HieuLenh
{
    // “Ga” đứng riêng có nhiều nghĩa, chỉ nhận trong mẫu câu hỏi về khí gas.
    [GeneratedRegex(@"^(?:(?:thế|vậy|cho tôi hỏi|cho mình hỏi|hiện tại|bây giờ) )?(?:(?:trong nhà|nhà mình|trong phòng|ở đây) )?có (?:ga|gat) không(?: vậy| ạ| nhỉ)?$")]
    private static partial Regex HoiCoGa();

    private static LenhGiongNoi? HoiCamBien(string cau)
    {
        var noiDung = $" {cau} ";
        CamBienHoi? loai = HoiCoGa().IsMatch(cau) ? CamBienHoi.Gas : null;
        foreach (var (cum, camBien) in TuDien.CamBien)
        {
            if (!noiDung.Contains(cum, StringComparison.Ordinal)) continue;
            if (loai != null && loai != camBien) return new(HanhDongGiongNoi.NhieuLenh);
            loai = camBien;
        }
        return loai == null ? null : new(HanhDongGiongNoi.HoiCamBien, CamBien: loai);
    }

    private static LenhGiongNoi? HoiTrangThai(string ten)
    {
        var dich = HieuDich(HanhDongGiongNoi.HoiTrangThai, ten);
        if (dich?.HanhDong is HanhDongGiongNoi.ThieuPhong or HanhDongGiongNoi.ChuaHoTro) return dich;
        return dich?.ThietBi != null ? dich : null;
    }
}
