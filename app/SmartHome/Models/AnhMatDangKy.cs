namespace SmartHome.Models;

// Ket qua xet mot anh dang ky: dat, hoac ly do khong dat
public enum KiemTraAnhMat
{
    Dat,
    KhongThayMat,
    NhieuMat,
    MatQuaNho,
    ChuaCoModel,
}

// Mot anh dang ky da qua kiem tra: khung goc, mat chinh va embedding 512 so (da chuan hoa L2)
public sealed record AnhMatDangKy(KhungHinh Khung, MatPhatHien Mat, float[] Embedding);

public sealed record KetQuaChupMat(KiemTraAnhMat KetQua, AnhMatDangKy? Anh);
