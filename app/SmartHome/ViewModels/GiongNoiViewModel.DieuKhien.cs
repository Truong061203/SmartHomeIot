using SmartHome.Models;
using SmartHome.Services.DieuPhoi;
using SmartHome.Services.Voice;

namespace SmartHome.ViewModels;

public sealed partial class GiongNoiViewModel
{
    private async Task XuLyBatTatAsync(LenhGiongNoi lenh)
    {
        if (!_dv.Mqtt.CoThietBi && !_dv.DieuPhoi.CheDoMock)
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
        bool tatHetThietBi = !bat && thietBi.Length == 4 && thietBi.Contains(ThietBi.Quat);
        bool giuQuat = false;
        // Kiểm tra cả nhóm trước khi gửi. Với lệnh tắt hết, vẫn tắt đèn nếu gas đang khóa quạt.
        if (yeuCau.Length > 1)
        {
            foreach (var yc in yeuCau)
            {
                if (QuyTacDieuKhien.KiemTra(yc, (_dv.Mqtt.DaKetNoi || _dv.Mqtt.QuaUsb), _dv.Mqtt.QuatBiKhoaGas) is not { } loi) continue;
                if (tatHetThietBi && loi == KetQuaDieuKhien.QuatBiKhoa)
                {
                    giuQuat = true;
                    continue;
                }
                await BaoKetQuaAsync([loi], bat, thietBi);
                return;
            }
        }
        if (_daDong) return;
        // Gửi cùng lúc để cả nhóm chỉ chờ ESP32 xác nhận một lần
        var ketQua = await Task.WhenAll(yeuCau.Select(yc => giuQuat && yc.ThietBi == ThietBi.Quat
            ? Task.FromResult(KetQuaDieuKhien.QuatBiKhoa)
            : _dv.DieuPhoi.DieuKhienAsync(yc, _dong.Token)));
        await BaoKetQuaAsync(ketQua, bat, thietBi);
    }

    private Task BaoKetQuaAsync(KetQuaDieuKhien[] ketQua, bool bat, ThietBi[] thietBi)
    {
        static bool DaGuiDi(KetQuaDieuKhien kq) => QuyTacDieuKhien.ThanhCong(kq) || kq == KetQuaDieuKhien.KhongPhanHoi;
        var loi = ketQua.Where(kq => !DaGuiDi(kq)).ToList();
        if (loi.Count == ketQua.Length) return BaoKhongGuiAsync(loi[0]);
        if (!bat && thietBi.Length == 4 && loi is [KetQuaDieuKhien.QuatBiKhoa] &&
            ketQua.All(kq => kq is KetQuaDieuKhien.QuatBiKhoa or KetQuaDieuKhien.DaXacNhan or KetQuaDieuKhien.DaSan))
            return TraLoiAsync(new(false, "Đã tắt 3 đèn. Quạt vẫn chạy để thông gió",
                LoaiTinNhanGiongNoi.KhongHieu, TenCac(thietBi.Where(tb => tb != ThietBi.Quat))), "tat_den", "khoa_quat");
        if (loi.Count > 0)
            return TraLoiAsync(new(false, loi.Contains(KetQuaDieuKhien.QuatBiKhoa)
                ? "Quạt vẫn chạy để thông gió. Đã gửi lệnh tới" : "Chỉ gửi được một phần lệnh. Đã gửi tới", LoaiTinNhanGiongNoi.KhongHieu,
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
