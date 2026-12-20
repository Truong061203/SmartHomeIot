using System.Text.RegularExpressions;
using SmartHome.Models;

namespace SmartHome.Services.Voice;

internal static partial class TrichXuatThucThe
{
    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex DauPhanCach();

    internal static string ChuanHoa(string cau) =>
        DauPhanCach().Replace(cau.Normalize().ToLowerInvariant(), " ").Trim();

    internal static string SuaHanhDong(string cau)
    {
        var tu = cau.Split(' ');
        for (int i = 0; i < tu.Length; i++)
        {
            if (tu[i] == "tất" && i + 1 < tu.Length && tu[i + 1] != "cả") tu[i] = "tắt";
            else if (TuDien.HanhDong.TryGetValue(tu[i], out var hd)) tu[i] = hd;
        }
        return string.Join(" ", tu);
    }

    // Chỉ sửa cụm vị trí ngay sau tên đèn, không sửa các từ rời trong câu.
    internal static string SuaTenDen(string cau)
    {
        var tu = cau.Split(' ');
        for (int i = 0; i + 2 < tu.Length; i++)
        {
            if (tu[i] is not ("đèn" or "đen" or "đền" or "đến" or "đêm")) continue;
            if (!TuDien.ViTri.TryGetValue($"{tu[i+1]} {tu[i+2]}", out var viTri)) continue;
            var ten = viTri.Split(' ');
            tu[i] = "đèn";
            tu[i+1] = ten[0];
            tu[i+2] = ten[1];
        }
        return string.Join(" ", tu);
    }

    internal static string BoCumThua(string dich)
    {
        var tu = dich.Split(' ');
        int dau = 0, cuoi = tu.Length;
        while (dau + 1 < cuoi && LaCumGiup(tu[dau], tu[dau+1])) dau += 2;
        while (cuoi > dau)
        {
            if (tu[cuoi-1] is "nhé" or "nha" or "ạ" or "với" or "đi" or "giùm" or "hộ"
                or "này" or "đó" or "luôn" or "cái") cuoi--;
            else if (cuoi - dau >= 2 && (LaCumGiup(tu[cuoi-2], tu[cuoi-1]) ||
                (tu[cuoi-2] == "một" && tu[cuoi-1] == "chút"))) cuoi -= 2;
            else break;
        }
        return string.Join(" ", tu, dau, cuoi-dau);
    }

    private static bool LaCumGiup(string dongTu, string nguoi) =>
        dongTu is "giúp" or "giùm" or "cho" or "hộ" && nguoi is "tôi" or "mình" or "tao" or "tớ" or "em" or "anh" or "chị";

    internal static bool ViTriChuaHoTro(string ten)
    {
        ten = ChuanHoaThietBi(BoCumThua(ten));
        if (ten.StartsWith("đèn ", StringComparison.Ordinal)) ten = ten[4..];
        if (ten.StartsWith("ở ", StringComparison.Ordinal)) ten = ten[2..];
        return TuDien.ChuaHoTro.Contains(ten);
    }

    internal static LenhGiongNoi? HieuDich(HanhDongGiongNoi hd, string dich)
    {
        dich = SuaTenDen(BoCumThua(dich));
        if (hd == HanhDongGiongNoi.Bat && dich.EndsWith(" lên", StringComparison.Ordinal))
            dich = dich[..^4];
        if (ViTriChuaHoTro(dich)) return new(HanhDongGiongNoi.ChuaHoTro);
        if (dich is "đèn" or "điện" or "đè hành phong khách" or "đèn hành phòng khách")
            return new(HanhDongGiongNoi.ThieuPhong, HanhDongChoPhong:
                hd == HanhDongGiongNoi.ThieuHanhDong ? null : hd);
        if (dich is "tất cả đèn" or "hết đèn" or "toàn bộ đèn" or "tất cả các đèn")
            return new(hd, TatCaDen: true);
        if (hd == HanhDongGiongNoi.Tat && dich is "hết thiết bị" or "tất cả thiết bị" or "tất cả các thiết bị" or "tất cả các cái thiết bị")
            return new(hd, DanhSach: [ThietBi.DenPhongKhach, ThietBi.DenPhongNgu, ThietBi.DenHanhLang, ThietBi.Quat]);

        // Chỉ chấp nhận khi hiểu trọn từng vế, tránh gửi một phần câu lệnh.
        var ds = new List<ThietBi>();
        foreach (var phan in dich.Split(" và ", StringSplitOptions.None))
        {
            var ten = SuaTenDen(ChuanHoaThietBi(phan));
            ThietBi? tb = ten switch
            {
                "đèn phòng khách" => ThietBi.DenPhongKhach,
                "đèn phòng ngủ" or "đèn ngủ" => ThietBi.DenPhongNgu,
                "đèn hành lang" or "điển hình lên" => ThietBi.DenHanhLang,
                "quạt" or "quạt hút" or "quạt hút mùi" or "quạt phòng ngủ" or "quạt phòng khách" => ThietBi.Quat,
                "phòng khách" when ds.Count > 0 && ds[^1] != ThietBi.Quat => ThietBi.DenPhongKhach,
                "phòng ngủ" when ds.Count > 0 && ds[^1] != ThietBi.Quat => ThietBi.DenPhongNgu,
                "hành lang" when ds.Count > 0 && ds[^1] != ThietBi.Quat => ThietBi.DenHanhLang,
                _ => null,
            };
            if (tb is null) return null;
            if (!ds.Contains(tb.Value)) ds.Add(tb.Value);
        }
        return ds.Count == 1 ? new(hd, ds[0]) : new(hd, DanhSach: ds);
    }

    private static string ChuanHoaThietBi(string ten)
    {
        if (ten.StartsWith("cái ", StringComparison.Ordinal) || ten.StartsWith("con ", StringComparison.Ordinal)) ten = ten[4..];
        else if (ten.StartsWith("chiếc ", StringComparison.Ordinal)) ten = ten[6..];
        ten = ten.Replace(" ở trong ", " ở ", StringComparison.Ordinal);
        if (ten.StartsWith("bóng đèn ", StringComparison.Ordinal)) ten = ten[5..];
        if (ten.StartsWith("điện ", StringComparison.Ordinal)) ten = "đèn " + ten[5..];
        return ten.Replace("đèn của ", "đèn ", StringComparison.Ordinal)
            .Replace("đèn ở ", "đèn ", StringComparison.Ordinal)
            .Replace("đèn trong ", "đèn ", StringComparison.Ordinal)
            .Replace("quạt ở ", "quạt ", StringComparison.Ordinal);
    }

}
