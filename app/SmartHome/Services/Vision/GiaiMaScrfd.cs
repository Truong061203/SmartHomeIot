using SmartHome.Models;

namespace SmartHome.Services.Vision;

// Giai ma dau ra model SCRFD (det_500m): moi buoc 8/16/32 co diem, khung (4) va diem moc (10),
// 2 anchor moi o luoi. Toa do chia ti le de tra ve khung goc.
internal static class GiaiMaScrfd
{
    public const int SoAnchor = 2;

    public sealed record DauRaBuoc(int Buoc, float[] Diem, float[] Khung, float[] DiemMoc);

    public static List<MatPhatHien> GiaiMa(IEnumerable<DauRaBuoc> cacBuoc, int kichThuocVao, float tiLe, float nguongDiem)
    {
        var ketQua = new List<MatPhatHien>();
        foreach (var b in cacBuoc)
        {
            int rongLuoi = kichThuocVao / b.Buoc;
            for (int i = 0; i < b.Diem.Length; i++)
            {
                if (b.Diem[i] < nguongDiem) continue;
                int o = i / SoAnchor;
                float cx = o % rongLuoi * b.Buoc;
                float cy = o / rongLuoi * b.Buoc;
                ketQua.Add(TaoMat(b, i, cx, cy, tiLe));
            }
        }
        return ketQua;
    }

    private static MatPhatHien TaoMat(DauRaBuoc b, int i, float cx, float cy, float tiLe)
    {
        float x1 = (cx - b.Khung[i * 4] * b.Buoc) / tiLe;
        float y1 = (cy - b.Khung[i * 4 + 1] * b.Buoc) / tiLe;
        float x2 = (cx + b.Khung[i * 4 + 2] * b.Buoc) / tiLe;
        float y2 = (cy + b.Khung[i * 4 + 3] * b.Buoc) / tiLe;

        var diemMoc = new float[10];
        for (int k = 0; k < 5; k++)
        {
            diemMoc[k * 2] = (cx + b.DiemMoc[i * 10 + k * 2] * b.Buoc) / tiLe;
            diemMoc[k * 2 + 1] = (cy + b.DiemMoc[i * 10 + k * 2 + 1] * b.Buoc) / tiLe;
        }
        return new MatPhatHien(x1, y1, x2 - x1, y2 - y1, b.Diem[i], diemMoc);
    }

    // Bo khung trung nhau (IoU > nguong), giu khung diem cao hon
    public static List<MatPhatHien> LocTrung(List<MatPhatHien> cacMat, float nguongIou)
    {
        var giuLai = new List<MatPhatHien>();
        foreach (var mat in cacMat.OrderByDescending(m => m.DoTinCay))
        {
            if (giuLai.TrueForAll(m => Iou(m, mat) <= nguongIou)) giuLai.Add(mat);
        }
        return giuLai;
    }

    public static float Iou(MatPhatHien a, MatPhatHien b)
    {
        float rong = Math.Min(a.X + a.Rong, b.X + b.Rong) - Math.Max(a.X, b.X);
        float cao = Math.Min(a.Y + a.Cao, b.Y + b.Cao) - Math.Max(a.Y, b.Y);
        if (rong <= 0 || cao <= 0) return 0;
        float giao = rong * cao;
        return giao / (a.Rong * a.Cao + b.Rong * b.Cao - giao);
    }
}
