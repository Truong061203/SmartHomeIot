using SmartHome.Models;
using static SmartHome.Services.Voice.TrichXuatThucThe;

namespace SmartHome.Services.Voice;

// Phần hiểu câu trả lời ngắn khi app đang chờ người dùng bổ sung hành động hoặc tên phòng.
// Các biến thể nghe sai ở đây chỉ dùng khi có ngữ cảnh, không áp dụng cho câu nói bình thường.
public static partial class HieuLenh
{
    private static LenhGiongNoi? TraLoiNgan(string cau, LenhGiongNoi dangHoi) => dangHoi switch
    {
        { HanhDong: HanhDongGiongNoi.ThieuHanhDong } => TraLoiHanhDong(cau, dangHoi),
        { HanhDong: HanhDongGiongNoi.ThieuPhong, HanhDongChoPhong: HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat or HanhDongGiongNoi.HoiTrangThai }
            => TraLoiPhong(cau, dangHoi.HanhDongChoPhong.Value),
        _ => null,
    };

    // "tắt", "tắt đi", "bậc lên"; thêm "tắt đèn" khi đang hỏi về đèn
    private static LenhGiongNoi? TraLoiHanhDong(string cau, LenhGiongNoi dangHoi)
    {
        if (cau is "mở" or "mở đi" && dangHoi.ThietBi is ThietBi.DenPhongKhach
            or ThietBi.DenPhongNgu or ThietBi.DenHanhLang or ThietBi.Quat)
            return dangHoi with { HanhDong = HanhDongGiongNoi.Bat };
        var dap = BoCumThua(SuaHanhDong(cau));
        if (dap.StartsWith("bật ", StringComparison.Ordinal) && dap.EndsWith(" lên", StringComparison.Ordinal))
            dap = dap[..^4];
        if (dangHoi.ThietBi != ThietBi.Quat && dap is "bật đèn" or "bật điện" or "tắt đèn" or "tắt điện")
            dap = dap[..3];
        return dap switch
        {
            "bật" => dangHoi with { HanhDong = HanhDongGiongNoi.Bat },
            "tắt" or "tất" => dangHoi with { HanhDong = HanhDongGiongNoi.Tat },
            _ => null,
        };
    }

    // "phòng khách", "phong cách", "ở phòng ngủ nhé"; hành động giữ theo câu đầu
    private static LenhGiongNoi? TraLoiPhong(string cau, HanhDongGiongNoi hd)
    {
        var ten = BoCumThua(SuaHanhDong(cau));
        var dongTu = hd == HanhDongGiongNoi.Bat ? "bật " : "tắt ";
        if (hd != HanhDongGiongNoi.HoiTrangThai && ten.StartsWith(dongTu, StringComparison.Ordinal)) ten = ten[dongTu.Length..];
        if (hd is HanhDongGiongNoi.Bat or HanhDongGiongNoi.Tat && ten is "cả hai phòng" or "cả 2 phòng")
            return new(hd, DanhSach: [ThietBi.DenPhongKhach, ThietBi.DenPhongNgu]);
        if (ViTriChuaHoTro(ten)) return new(HanhDongGiongNoi.ChuaHoTro);
        ten = SuaTenDen(ten);
        if (!ten.StartsWith("đèn ", StringComparison.Ordinal) && !ten.StartsWith("điện ", StringComparison.Ordinal))
            ten = SuaTenDen("đèn " + ten);
        var lenh = HieuDich(hd, ten);
        // Không dùng hành động của lượt trước cho thiết bị khác hoặc cả nhóm.
        return lenh?.HanhDong == hd && lenh.ThietBi is ThietBi.DenPhongKhach
            or ThietBi.DenPhongNgu or ThietBi.DenHanhLang ? lenh : null;
    }
}
