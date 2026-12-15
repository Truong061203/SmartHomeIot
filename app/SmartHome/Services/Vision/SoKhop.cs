using SmartHome.Models;

namespace SmartHome.Services.Vision;

// So khop embedding (thuan, khong goi model). Do giong = cosine, -1..1, cang lon cang giong.
public static class SoKhop
{
    public static float DoGiong(float[] a, float[] b)
    {
        if (a.Length != b.Length) throw new ArgumentException("Hai embedding khác độ dài");
        double tich = 0, binhA = 0, binhB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            tich += a[i] * b[i];
            binhA += a[i] * a[i];
            binhB += b[i] * b[i];
        }
        return binhA == 0 || binhB == 0 ? 0 : (float)(tich / Math.Sqrt(binhA * binhB));
    }

    public static void ChuanHoaL2(float[] v)
    {
        double tong = 0;
        foreach (float x in v) tong += x * x;
        if (tong == 0) return;
        float chia = (float)Math.Sqrt(tong);
        for (int i = 0; i < v.Length; i++) v[i] /= chia;
    }

    // Mau cua nguoi KHAC (khong tinh boQuaId) giong anh nay tu nguong tro len; khong co thi null
    public static MauKhuonMat? TimTrung(float[] e, IReadOnlyList<MauKhuonMat> mau, int boQuaId, double nguong)
    {
        MauKhuonMat? tot = null;
        float diemTot = float.MinValue;
        foreach (var m in mau.Where(m => m.NguoiDungId != boQuaId))
        {
            float diem = DoGiong(e, m.Embedding);
            if (diem > diemTot) (tot, diemTot) = (m, diem);
        }
        return tot is not null && diemTot >= nguong ? tot : null;
    }

    // Lay mau giong nhat (mot nguoi co nhieu mau thi lay mau cao nhat). Duoi nguong van tra ten
    // nguoi gan nhat de ghi log, nhung Khop = false. Khong co mau nao: NguoiDungId = null.
    public static KetQuaSoKhop TimNguoiGiongNhat(float[] e, IReadOnlyList<MauKhuonMat> mau, double nguong)
    {
        MauKhuonMat? tot = null;
        float diemTot = float.MinValue;
        foreach (var m in mau)
        {
            float diem = DoGiong(e, m.Embedding);
            if (diem > diemTot) (tot, diemTot) = (m, diem);
        }
        if (tot is null) return new KetQuaSoKhop(null, null, 0, false);
        return new KetQuaSoKhop(tot.NguoiDungId, tot.TenDangNhap, diemTot, diemTot >= nguong) { HoTen = tot.HoTen, DuocMoCua = tot.DuocMoCua };
    }
}
