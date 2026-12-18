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

    // Nhung nguoi co mat trung voi nguoi khac: Id -> mau cua nguoi trung giong nhat. Trung thi ca hai deu co mat.
    public static IReadOnlyDictionary<int, MauKhuonMat> TimCacNguoiTrung(IReadOnlyList<MauKhuonMat> mau, double nguong)
    {
        var trung = new Dictionary<int, (MauKhuonMat Voi, float Diem)>();
        for (int i = 0; i < mau.Count; i++)
        {
            for (int j = i + 1; j < mau.Count; j++)
            {
                if (mau[i].NguoiDungId == mau[j].NguoiDungId) continue;
                float diem = DoGiong(mau[i].Embedding, mau[j].Embedding);
                if (diem < nguong) continue;
                Ghi(mau[i].NguoiDungId, mau[j], diem);
                Ghi(mau[j].NguoiDungId, mau[i], diem);
            }
        }
        return trung.ToDictionary(t => t.Key, t => t.Value.Voi);

        void Ghi(int id, MauKhuonMat voi, float diem)
        {
            if (!trung.TryGetValue(id, out var cu) || diem > cu.Diem) trung[id] = (voi, diem);
        }
    }

    // Moi nguoi lay mau giong nhat cua ho, roi chon nguoi diem cao nhat. Duoi nguong van tra ten nguoi
    // gan nhat de ghi log, nhung Khop = false. Khong co mau nao: NguoiDungId = null.
    // mau gom ca nguoi bi trung mat, de ho khong bi coi la nguoi la.
    public static KetQuaSoKhop ChonNguoi(float[] e, IReadOnlyList<MauKhuonMat> mau,
        IReadOnlyDictionary<int, MauKhuonMat> trung, CauHinhNhanDien cauHinh)
    {
        var xepHang = mau
            .Select(m => (Mau: m, Diem: DoGiong(e, m.Embedding)))
            .GroupBy(x => x.Mau.NguoiDungId)
            .Select(g => g.MaxBy(x => x.Diem))
            .OrderByDescending(x => x.Diem)
            .Take(2)
            .ToList();
        if (xepHang.Count == 0) return new KetQuaSoKhop(null, null, 0, false);

        var (tot, diem) = xepHang[0];
        bool duNguong = diem >= cauHinh.Nguong;
        var lyDo = LyDoKhongChon.Khong;
        if (duNguong && trung.ContainsKey(tot.NguoiDungId)) lyDo = LyDoKhongChon.TrungHoSo;
        else if (duNguong && xepHang.Count > 1 && diem - xepHang[1].Diem < cauHinh.KhoangCachToiThieu)
            lyDo = LyDoKhongChon.SatNguoiKhac;

        return new KetQuaSoKhop(tot.NguoiDungId, tot.TenDangNhap, diem, duNguong && lyDo == LyDoKhongChon.Khong)
        {
            HoTen = tot.HoTen,
            DuocMoCua = tot.DuocMoCua,
            LyDo = lyDo,
        };
    }
}
