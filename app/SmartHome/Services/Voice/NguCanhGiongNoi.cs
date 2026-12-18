using SmartHome.Models;

namespace SmartHome.Services.Voice;

// Mỗi trang có một phiên riêng. Đo hạn lúc bấm mic để thời gian thu và nhận dạng
// không làm mất câu trả lời đã bắt đầu đúng hạn.
public sealed class NguCanhGiongNoi(TimeProvider dongHo)
{
    public const int SoGiayCho = 8;
    private LenhGiongNoi? _cho;
    private long _batDau;
    private bool _daHoiLai;

    // laHoiLai: lần hỏi thứ hai cho cùng một câu, sau lần này nghe hỏng nữa thì thôi
    public void SauKhiHoi(LenhGiongNoi lenh, bool laHoiLai = false)
    {
        _daHoiLai = laHoiLai;
        _cho = lenh switch
        {
            { HanhDong: HanhDongGiongNoi.ThieuPhong, HanhDongChoPhong: HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat or HanhDongGiongNoi.HoiTrangThai } => lenh,
            { HanhDong: HanhDongGiongNoi.ThieuHanhDong, DanhSach: null, ThietBi: ThietBi.DenPhongKhach
                or ThietBi.DenPhongNgu or ThietBi.DenHanhLang or ThietBi.Quat } => lenh,
            { HanhDong: HanhDongGiongNoi.ThieuHanhDong, TatCaDen: true } => lenh,
            _ => null,
        };
        _batDau = dongHo.GetTimestamp();
    }

    public LenhGiongNoi? LayChoLuotGhi()
    {
        var lenh = _cho;
        _cho = null;
        return lenh != null && dongHo.GetElapsedTime(_batDau) < TimeSpan.FromSeconds(SoGiayCho) ? lenh : null;
    }

    // Câu trả lời không hiểu được (kể cả chỉ nghe ra "đèn") thì hỏi lại đúng một lần.
    // Lệnh mới và lệnh hủy không rơi vào đây nên ngữ cảnh cũ mất luôn.
    public bool NenHoiLai(LenhGiongNoi? dangHoi, LenhGiongNoi? traLoi) =>
        dangHoi != null && !_daHoiLai &&
        traLoi is null or { HanhDong: HanhDongGiongNoi.ThieuPhong, HanhDongChoPhong: null };

    public void Xoa() => _cho = null;
}
