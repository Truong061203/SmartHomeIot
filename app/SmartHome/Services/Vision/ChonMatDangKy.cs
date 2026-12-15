using SmartHome.Models;

namespace SmartHome.Services.Vision;

// Anh dang ky phai ro mot nguoi: lay mat lon nhat, du lon; co mat thu hai dang ke thi bo anh.
// Mat nho hon nua nguong (nguoi xa phia sau, nhan nham) thi khong tinh la nguoi thu hai.
public static class ChonMatDangKy
{
    public static (KiemTraAnhMat KetQua, MatPhatHien? Mat) Xet(IReadOnlyList<MatPhatHien> cacMat, int matNhoNhatPx)
    {
        if (cacMat.Count == 0) return (KiemTraAnhMat.KhongThayMat, null);

        var dangKe = cacMat.Where(m => m.CanhNho >= matNhoNhatPx / 2f).ToList();
        if (dangKe.Count > 1) return (KiemTraAnhMat.NhieuMat, null);

        var lonNhat = cacMat.MaxBy(m => m.CanhNho)!;
        if (lonNhat.CanhNho < matNhoNhatPx) return (KiemTraAnhMat.MatQuaNho, null);
        return (KiemTraAnhMat.Dat, lonNhat);
    }
}
