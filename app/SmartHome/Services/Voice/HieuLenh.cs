using System.Globalization;
using System.Text;
using SmartHome.Models;

namespace SmartHome.Services.Voice;

// Thuan: khong dung Whisper/NAudio. Phan tich cau da nhan dang giong noi thanh LenhGiongNoi.
public static class HieuLenh
{
    public static LenhGiongNoi? Hieu(string? cauNoi)
    {
        if (string.IsNullOrWhiteSpace(cauNoi)) return null;
        var c = BoDauVaThuong(cauNoi);

        var coCua = c.Contains("cua");
        var coMoBat = c.Contains("mo") || c.Contains("bat") || c.Contains("bac");
        if (coCua && coMoBat) return new LenhGiongNoi(HanhDongGiongNoi.TuChoiMoCua);

        HanhDongGiongNoi? hanhDong = coMoBat ? HanhDongGiongNoi.Bat
            : c.Contains("tat") ? HanhDongGiongNoi.Tat
            : null;

        if (hanhDong is not null)
        {
            if (c.Contains("tat ca") || c.Contains("het den"))
                return new LenhGiongNoi(hanhDong.Value, TatCaDen: true);
            if (c.Contains("phong khach"))
                return new LenhGiongNoi(hanhDong.Value, ThietBi.DenPhongKhach);
            if (c.Contains("phong ngu"))
                return new LenhGiongNoi(hanhDong.Value, ThietBi.DenPhongNgu);
            if (c.Contains("hanh lang"))
                return new LenhGiongNoi(hanhDong.Value, ThietBi.DenHanhLang);
            if (c.Contains("quat"))
                return new LenhGiongNoi(hanhDong.Value, ThietBi.Quat);
        }

        if (c.Contains("nhiet do")) return new LenhGiongNoi(HanhDongGiongNoi.HoiCamBien, CamBien: CamBienHoi.NhietDo);
        if (c.Contains("do am")) return new LenhGiongNoi(HanhDongGiongNoi.HoiCamBien, CamBien: CamBienHoi.DoAm);
        if (c.Contains("gas")) return new LenhGiongNoi(HanhDongGiongNoi.HoiCamBien, CamBien: CamBienHoi.Gas);

        return null;
    }

    private static string BoDauVaThuong(string s)
    {
        var chuThuong = s.ToLowerInvariant().Replace('đ', 'd');
        var daTach = chuThuong.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(daTach.Length);
        foreach (var ch in daTach)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
