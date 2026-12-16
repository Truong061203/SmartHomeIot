namespace SmartHome.Services.Interfaces;

// Ghi am micro (NAudio) kieu giu nut de noi: BatDau() luc nhan nut, DungLaiAsync() luc tha.
public interface IGhiAmService
{
    // Kiem tra lai danh sach thiet bi ghi am (nut "Thu lai" khi khong thay micro)
    bool CoMicro { get; }

    bool DangGhi { get; }

    // Muc am thanh 0..1 de ve song, bao tu luong ghi am (khong o luong UI)
    event EventHandler<float>? MucAmThanhDoi;

    // Qua 8 giay (toi da theo thiet ke) thi tu dung, bao qua su kien nay thay vi DungLaiAsync
    event EventHandler<float[]>? TuDongDung;

    void BatDau();

    // Mau 16kHz mono, gia tri -1..1, cho Whisper.net
    Task<float[]> DungLaiAsync();
}
