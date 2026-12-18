using SmartHome.Models;

namespace SmartHome.Services.Voice;

internal static class CauDoc
{
    public static string DieuKhien(bool bat, IReadOnlyList<ThietBi> ds)
    {
        string ten = ds.Count == 1 ? ds[0] switch
        {
            ThietBi.DenPhongKhach => "khach",
            ThietBi.DenPhongNgu => "ngu",
            ThietBi.DenHanhLang => "hanh_lang",
            ThietBi.Quat => "quat",
            _ => throw new ArgumentOutOfRangeException(nameof(ds)),
        } : ds.Count == 3 && !ds.Contains(ThietBi.Quat) ? "den" : "nhom";
        return (bat ? "bat_" : "tat_") + ten;
    }

    public static string[] CamBien(CamBienHoi loai, MoiTruong? mt, bool online)
    {
        if (mt == null) return ["thieu"];
        var ds = new List<string>();
        if (!online) ds.Add("cu");
        if (loai == CamBienHoi.Gas)
        {
            ds.Add(mt.TrangThaiGas switch
            {
                "AN_TOAN" => "gas_an_toan",
                "CANH_BAO" => "gas_canh_bao",
                "THONG_GIO" => "gas_thong_gio",
                _ => "xem",
            });
        }
        else
        {
            bool nhiet = loai == CamBienHoi.NhietDo;
            double so = nhiet ? mt.NhietDo : mt.DoAm;
            if (!double.IsFinite(so) || so > 100 || so < (nhiet ? -100 : 0)) return ["xem"];
            int tron = (int)Math.Round(so, MidpointRounding.AwayFromZero);
            ds.Add(nhiet ? "nhiet" : "am");
            if (tron < 0) ds.Add("am_so");
            int n = Math.Abs(tron);
            int le = n < 20 ? 0 : n % 10;
            ds.Add(FormattableString.Invariant($"so_{n - le}"));
            if (le != 0)
                ds.Add(le switch
                {
                    1 => "mot", // hai mươi mốt
                    5 => "lam", // hai mươi lăm
                    _ => FormattableString.Invariant($"so_{le}"),
                });
            ds.Add(nhiet ? "do" : "phan_tram");
        }
        return [.. ds];
    }
}
