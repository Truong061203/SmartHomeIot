using OpenCvSharp;

namespace SmartHome.Services.Vision;

// Can mat ve mau ArcFace 112x112 theo 5 diem moc (mat trai, mat phai, mui, mep mieng trai, phai).
// Phep bien doi dong dang (xoay + co gian + dich) tinh bang binh phuong toi thieu, khong lat anh.
public static class CanMat
{
    public const int KichThuoc = 112;

    // Vi tri chuan 5 diem moc tren anh 112x112 cua InsightFace
    private static readonly (double X, double Y)[] Mau =
    [
        (38.2946, 51.6963), (73.5318, 51.5014), (56.0252, 71.7366), (41.5493, 92.3655), (70.7299, 92.2041),
    ];

    // Tra anh BGR 112x112, nguoi goi Dispose
    public static Mat Can(Mat khung, float[] diemMoc)
    {
        using var maTran = TinhMaTran(diemMoc);
        var ketQua = new Mat();
        Cv2.WarpAffine(khung, ketQua, maTran, new Size(KichThuoc, KichThuoc));
        return ketQua;
    }

    // u = a*x - b*y + tx ; v = b*x + a*y + ty. Tinh a, b tren diem da tru trong tam.
    private static Mat TinhMaTran(float[] diemMoc)
    {
        double xTb = 0, yTb = 0, uTb = 0, vTb = 0;
        for (int i = 0; i < Mau.Length; i++)
        {
            xTb += diemMoc[2 * i]; yTb += diemMoc[2 * i + 1];
            uTb += Mau[i].X; vTb += Mau[i].Y;
        }
        int n = Mau.Length;
        xTb /= n; yTb /= n; uTb /= n; vTb /= n;

        double tuA = 0, tuB = 0, mau = 0;
        for (int i = 0; i < n; i++)
        {
            double x = diemMoc[2 * i] - xTb, y = diemMoc[2 * i + 1] - yTb;
            double u = Mau[i].X - uTb, v = Mau[i].Y - vTb;
            tuA += x * u + y * v;
            tuB += x * v - y * u;
            mau += x * x + y * y;
        }
        double a = mau > 0 ? tuA / mau : 1, b = mau > 0 ? tuB / mau : 0;

        var m = new Mat(2, 3, MatType.CV_64FC1);
        m.Set(0, 0, a); m.Set(0, 1, -b); m.Set(0, 2, uTb - a * xTb + b * yTb);
        m.Set(1, 0, b); m.Set(1, 1, a); m.Set(1, 2, vTb - b * xTb - a * yTb);
        return m;
    }
}
