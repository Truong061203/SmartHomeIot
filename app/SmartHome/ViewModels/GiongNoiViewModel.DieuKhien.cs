using SmartHome.Models;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Voice;

namespace SmartHome.ViewModels;

public sealed partial class GiongNoiViewModel
{
    private async Task XuLyBatTatAsync(LenhGiongNoi lenh)
    {
        if (!_dv.Mqtt.Esp32Online && !_dv.DieuPhoi.CheDoMock)
        {
            await TraLoiAsync(new TinNhanGiongNoi(false, "Mất kết nối tới ESP32, chưa gửi được lệnh",
                LoaiTinNhanGiongNoi.Esp32MatKetNoi), "mat_ket_noi");
            return;
        }

        var thietBi = lenh.TatCaDen
            ? new[] { ThietBi.DenPhongKhach, ThietBi.DenPhongNgu, ThietBi.DenHanhLang }
            : lenh.DanhSach?.ToArray() ?? (lenh.ThietBi is { } tb ? new[] { tb } : []);

        if (thietBi.Length == 0)
        {
            await TraLoiAsync(new TinNhanGiongNoi(false, "Chưa hiểu lệnh này, bạn thử nói lại theo mẫu bên phải",
                LoaiTinNhanGiongNoi.KhongHieu), "khong_hieu");
            return;
        }

        bool bat = lenh.HanhDong == HanhDongGiongNoi.Bat;
        var yeuCau = thietBi.Select(mot => new YeuCauDieuKhien(_nguoi.Id, _nguoi.TenDangNhap,
            _nguoi.VaiTro, mot, bat, NguonLenh.Voice)).ToArray();
        await GuiNhomAsync(yeuCau, bat, thietBi);
    }

    private async Task HoiLaiAsync(LenhGiongNoi lenh, bool laHoiLai = false)
    {
        if (lenh.DanhSach != null || (lenh.HanhDong == HanhDongGiongNoi.ThieuPhong && lenh.HanhDongChoPhong == null))
        {
            await TraLoiAsync(new(false, "Bạn hãy nói cả hành động và tên thiết bị, ví dụ “tắt đèn phòng khách”.",
                LoaiTinNhanGiongNoi.KhongHieu), "khong_ro");
            return;
        }

        var (cau, tep, goiY) = lenh.HanhDongChoPhong switch
        {
            HanhDongGiongNoi.Bat => ("Bạn muốn bật đèn phòng nào?", "hoi_bat", "tên phòng"),
            HanhDongGiongNoi.Tat => ("Bạn muốn tắt đèn phòng nào?", "hoi_tat", "tên phòng"),
            HanhDongGiongNoi.HoiTrangThai => ("Bạn muốn hỏi trạng thái đèn phòng nào?", "hoi_trang_thai", "tên phòng"),
            _ => CauHoiThietBi(lenh),
        };
        string dau = laHoiLai ? "Tôi chưa nghe rõ. " : "";
        await TraLoiAsync(new(false, $"{dau}{cau} Bấm mic trong {NguCanhGiongNoi.SoGiayCho} giây rồi nói {goiY}.",
            LoaiTinNhanGiongNoi.KhongHieu), tep);
        if (!_daDong) _nguCanh.SauKhiHoi(lenh, laHoiLai);
    }

    private static (string, string, string) CauHoiThietBi(LenhGiongNoi lenh)
    {
        string ten = lenh.TatCaDen ? "tất cả đèn" : TenThietBi(lenh.ThietBi!.Value).ToLowerInvariant();
        string tep = lenh.ThietBi switch
        {
            ThietBi.DenPhongKhach => "hoi_khach",
            ThietBi.DenPhongNgu => "hoi_ngu",
            ThietBi.DenHanhLang => "hoi_hanh_lang",
            ThietBi.Quat => "hoi_quat",
            _ => "hoi_den",
        };
        return ($"Bạn muốn bật hay tắt {ten}?", tep, "“bật” hoặc “tắt”");
    }

    private async Task GuiNhomAsync(YeuCauDieuKhien[] yeuCau, bool bat, ThietBi[] thietBi)
    {
        // Kiểm tra cả nhóm trước khi gửi. Bộ điều phối vẫn kiểm tra lại khi thực thi.
        if (yeuCau.Length > 1)
        {
            foreach (var yc in yeuCau)
            {
                if (QuyTacDieuKhien.KiemTra(yc, _dv.Mqtt.DaKetNoi, _dv.Mqtt.QuatBiKhoaGas) is not { } loi) continue;
                await BaoKetQuaAsync([loi], bat, thietBi);
                return;
            }
        }
        if (_daDong) return;
        // Gửi cùng lúc để cả nhóm chỉ chờ ESP32 xác nhận một lần
        await BaoKetQuaAsync(await Task.WhenAll(yeuCau.Select(yc => _dv.DieuPhoi.DieuKhienAsync(yc, _dong.Token))), bat, thietBi);
    }

    private Task BaoKetQuaAsync(KetQuaDieuKhien[] ketQua, bool bat, ThietBi[] thietBi)
    {
        static bool DaGuiDi(KetQuaDieuKhien kq) => QuyTacDieuKhien.ThanhCong(kq) || kq == KetQuaDieuKhien.KhongPhanHoi;
        var loi = ketQua.Where(kq => !DaGuiDi(kq)).ToList();
        if (loi.Count == ketQua.Length) return BaoKhongGuiAsync(loi[0]);
        if (loi.Count > 0)
            return TraLoiAsync(new(false, "Chỉ gửi được một phần lệnh. Đã gửi tới", LoaiTinNhanGiongNoi.KhongHieu,
                TenCac(thietBi.Where((_, i) => DaGuiDi(ketQua[i])))), "mot_phan");

        // Loa luôn đọc "Đã gửi lệnh…"; đã xác nhận hay chưa chỉ báo bằng chữ
        string tep = CauDoc.DieuKhien(bat, thietBi);
        if (ketQua.Contains(KetQuaDieuKhien.KhongPhanHoi))
            return TraLoiAsync(new(false, "Đã gửi lệnh nhưng ESP32 chưa xác nhận", LoaiTinNhanGiongNoi.Esp32MatKetNoi,
                TenCac(thietBi.Where((_, i) => ketQua[i] == KetQuaDieuKhien.KhongPhanHoi))), tep);

        string viec = bat ? "bật" : "tắt";
        string cau = ketQua.Contains(KetQuaDieuKhien.DaGui) ? $"Đã gửi lệnh {viec}"
            : ketQua.Contains(KetQuaDieuKhien.DaXacNhan) ? $"Đã {viec}, ESP32 đã xác nhận"
            : $"Thiết bị đang {viec} sẵn";
        return TraLoiAsync(new(false, cau, LoaiTinNhanGiongNoi.ThanhCong, TenCac(thietBi)), tep);
    }

    private static string[] TenCac(IEnumerable<ThietBi> thietBi) => [.. thietBi.Select(TenThietBi)];

    private Task BaoKhongGuiAsync(KetQuaDieuKhien loi) => loi switch
    {
        KetQuaDieuKhien.KhongCoQuyen => TraLoiAsync(new(false, "Bạn chưa được cấp quyền điều khiển thiết bị này",
            LoaiTinNhanGiongNoi.KhongHieu), "quyen"),
        KetQuaDieuKhien.QuatBiKhoa => TraLoiAsync(new(false, "Gas đang cảnh báo, quạt giữ bật cho đến khi an toàn",
            LoaiTinNhanGiongNoi.KhongHieu), "khoa_quat"),
        _ => TraLoiAsync(new(false, "Mất kết nối tới ESP32, chưa gửi được lệnh",
            LoaiTinNhanGiongNoi.Esp32MatKetNoi), "mat_ket_noi"),
    };
}
