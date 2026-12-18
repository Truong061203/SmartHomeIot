namespace SmartHome.Models;

public enum HanhDongGiongNoi { Bat, Tat, HoiCamBien, TuChoiMoCua, ThieuPhong, NhieuLenh, ThieuHanhDong, Huy, HoiTrangThai, ChuaHoTro }

public enum CamBienHoi { NhietDo, DoAm, Gas }

// Ket qua HieuLenh.Hieu: hanh dong + thiet bi (hoac TatCaDen), hoac cau hoi cam bien, hoac tu choi mo cua
public sealed record LenhGiongNoi(
    HanhDongGiongNoi HanhDong,
    ThietBi? ThietBi = null,
    bool TatCaDen = false,
    CamBienHoi? CamBien = null,
    IReadOnlyList<ThietBi>? DanhSach = null,
    HanhDongGiongNoi? HanhDongChoPhong = null);
