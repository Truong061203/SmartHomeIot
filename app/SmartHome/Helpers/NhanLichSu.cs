using System.Globalization;
using SmartHome.Models;

namespace SmartHome.Helpers;

// Doi du lieu lich su thanh chu hien tren man Lich su
public static class NhanLichSu
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    // Mot ngay: chi gio. Nhieu ngay: "Hom nay 19:38", "13/12 21:05"
    public static string ThoiGian(DateTime luc, bool motNgay, DateTime bayGio)
    {
        if (motNgay) return luc.ToString("HH:mm:ss", Vi);
        return luc.Date == bayGio.Date ? $"Hôm nay {luc:HH:mm}" : luc.ToString("dd/MM HH:mm", Vi);
    }

    public static string CachMo(CachMo c) => c switch
    {
        Models.CachMo.Face => "Khuôn mặt",
        Models.CachMo.Fingerprint => "Vân tay",
        Models.CachMo.Pin => "Keypad PIN",
        Models.CachMo.App => "App",
        _ => "Từ xa (Blynk)",
    };

    public static string KetQuaRaVao(KetQuaRaVao k) => k == Models.KetQuaRaVao.Mo ? "Đã mở" : "Từ chối";

    public static string DoGiong(double? v) => v is null ? "—" : v.Value.ToString("0.00", Vi);

    public static string GhiChuRaVao(DongRaVao d) => (d.CachMo, d.KetQua) switch
    {
        (Models.CachMo.Face, Models.KetQuaRaVao.TuChoi) when d.NguoiLa => "Người lạ · không lưu ảnh",
        (Models.CachMo.Face, Models.KetQuaRaVao.TuChoi) => "Không có quyền mở cửa",
        (Models.CachMo.Face, _) => "3 khung liên tiếp",
        (Models.CachMo.App, _) => "Đã nhập lại mật khẩu",
        (Models.CachMo.Pin, Models.KetQuaRaVao.TuChoi) => "Sai PIN",
        (Models.CachMo.Pin, _) => "Mở tại keypad",
        (Models.CachMo.Fingerprint, _) => "Mở bằng vân tay",
        (_, Models.KetQuaRaVao.TuChoi) => "Lệnh từ xa bị từ chối",
        _ => "Lệnh từ xa",
    };

    public static string Nguon(NguonLenh n) => n switch
    {
        NguonLenh.Face => "Khuôn mặt",
        NguonLenh.Voice => "Giọng nói",
        NguonLenh.Button => "Nút trên app",
        _ => "Từ xa (Blynk)",
    };

    public static string ThietBi(ThietBi t) => t switch
    {
        Models.ThietBi.DenPhongKhach => "Đèn phòng khách",
        Models.ThietBi.DenPhongNgu => "Đèn phòng ngủ",
        Models.ThietBi.DenHanhLang => "Đèn hành lang",
        Models.ThietBi.Quat => "Quạt hút",
        _ => "Cửa",
    };

    public static string Lenh(string lenh) => lenh switch { "ON" => "Bật", "OFF" => "Tắt", "OPEN" => "Mở", _ => lenh };

    // "Bật lúc 19:40 · bởi truong (app)"; nguồn khác app chỉ ghi giờ
    public static string DongPhuLenh(LenhCuoi l)
    {
        string gio = l.ThoiGian.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        string dau = $"{Lenh(l.Lenh)} lúc {gio}";
        return l.Nguon == NguonLenh.Button && l.TenDangNhap is not null ? $"{dau} · bởi {l.TenDangNhap} (app)" : dau;
    }

    public static string KetQuaLenh(KetQuaLenh k) => k switch
    {
        Models.KetQuaLenh.Ok => "Thành công",
        Models.KetQuaLenh.Chan => "Bị chặn",
        _ => "Lỗi",
    };

    public static string Loai(LoaiCanhBao l) => l switch
    {
        LoaiCanhBao.Gas => "Gas",
        LoaiCanhBao.DotNhap => "Đột nhập",
        LoaiCanhBao.NguoiLa => "Người lạ",
        _ => "Kết nối",
    };

    // Giay dung 1 so le: 0,39 s
    public static string Giay(double giay) => giay.ToString("0.00", Vi) + " s";

    // Trung binh thoi gian phan hoi (giay) cua cac lenh thanh cong co do thoi gian; null neu khong co
    public static double? TrungBinhGiay(IEnumerable<DongNhatKy> dong, Func<DongNhatKy, bool> loc)
    {
        var ms = dong.Where(d => d.KetQua == Models.KetQuaLenh.Ok && d.Ms is not null && loc(d)).Select(d => d.Ms!.Value).ToList();
        return ms.Count == 0 ? null : ms.Average() / 1000.0;
    }
}
