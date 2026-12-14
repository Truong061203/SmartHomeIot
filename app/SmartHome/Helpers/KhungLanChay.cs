using System.Globalization;
using System.Text;

namespace SmartHome.Helpers;

/// <summary>
/// Dong khung danh dau dau/cuoi moi lan chay app trong file log (mau A: khung o vuong).
/// Nho khung, biet ngay lan chay nao va biet lan nao bi tat ngang (thieu khung ket thuc).
/// </summary>
public static class KhungLanChay
{
    private const int DoRong = 70;

    public static string TaoKhungMo(int lanChay, DateTime batDau, string phienBan, string thuMucData, string broker, string mucLog)
    {
        string[] dong =
        [
            $"SMARTHOME – LẦN CHẠY #{lanChay} – {batDau.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture)}",
            $"Phiên bản {phienBan} · Mức log {mucLog}",
            "Data: " + CatNguyenKhung(thuMucData, DoRong - 2 - 6).TrimEnd(),
            $"Broker: {broker}",
        ];

        var sb = new StringBuilder();
        sb.Append('╔').Append('═', DoRong).Append('╗').Append('\n');
        foreach (string d in dong)
        {
            sb.Append("║ ").Append(CatNguyenKhung(d, DoRong - 2)).Append(" ║").Append('\n');
        }
        sb.Append('╚').Append('═', DoRong).Append('╝').Append('\n');
        return sb.ToString();
    }

    public static string TaoKhungDong(int lanChay, TimeSpan thoiGianChay, int soLoi, int soCanhBao)
    {
        int tongPhut = (int)thoiGianChay.TotalMinutes;
        int gio = tongPhut / 60;
        int phut = tongPhut % 60;
        string thoiGian = gio > 0 ? $"{gio} giờ {phut} phút" : $"{phut} phút {thoiGianChay.Seconds} giây";

        string noiDung = $" KẾT THÚC LẦN CHẠY #{lanChay} · chạy {thoiGian} · {soLoi} lỗi · {soCanhBao} cảnh báo ";
        int gach = Math.Max(3, (DoRong + 2 - noiDung.Length) / 2);
        return "╚" + new string('═', gach) + noiDung + new string('═', gach) + "╝\n";
    }

    // Khung co do rong co dinh; chuoi dai hon thi giu phan cuoi (duong dan: cuoi moi quan trong), them "…" o dau.
    private static string CatNguyenKhung(string vanBan, int doRong) =>
        vanBan.Length > doRong ? "…" + vanBan[^(doRong - 1)..] : vanBan.PadRight(doRong);
}
