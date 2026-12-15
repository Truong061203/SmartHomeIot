namespace SmartHome.Models;

// Bang khuon_mat: 1 anh dang ky moi nguoi (du lieu cu co the con 2-3). Xoa nguoi thi xoa mat theo.
public class KhuonMat
{
    public int Id { get; set; }
    public int NguoiDungId { get; set; }
    public int ThuTu { get; set; }
    // 512 float32 da chuan hoa L2 = 2048 byte
    public byte[] Embedding { get; set; } = [];
    // Duong dan tuong doi tu thu muc data/
    public string AnhMau { get; set; } = "";
    public DateTime NgayTao { get; set; }
}
