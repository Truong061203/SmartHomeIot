namespace SmartHome.Models;

// Mat tim duoc, toa do pixel tren khung goc. DiemMoc: 5 diem (mat trai, mat phai, mui,
// mep mieng trai, mep mieng phai), x va y xen ke; dung de can mat truoc khi lay embedding.
public sealed record MatPhatHien(float X, float Y, float Rong, float Cao, float DoTinCay, float[] DiemMoc)
{
    public float CanhNho => Math.Min(Rong, Cao);
}
