namespace SmartHome.Models;

// Ket qua mot khung nhan dien. MatChinh: mat lon nhat va du lon (>= MatNhoNhatPx), null neu khong co.
// Embedding cua MatChinh (512 so, chuan hoa L2), null khi khong co mat hoac thieu model. Khong ghi log.
// SoKhop: nguoi giong nhat trong cac mau da dang ky, null khi khong co embedding hoac chua co mau.
public sealed record KetQuaNhanDien(MatPhatHien? MatChinh, int SoMat, int RongKhung, int CaoKhung, float[]? Embedding = null)
{
    public KetQuaSoKhop? SoKhop { get; init; }
    public TrangThaiNhanDien TrangThai { get; init; }
}
