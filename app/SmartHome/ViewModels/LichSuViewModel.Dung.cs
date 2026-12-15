using SmartHome.Helpers;
using SmartHome.Models;

namespace SmartHome.ViewModels;

// Loc trong bo nho va dung cac dong hien thi, nhan chip, the thong ke
public sealed partial class LichSuViewModel
{
    private static bool Khop(string chon, string gia) => chon == TatCa || chon == gia;

    private void Dung()
    {
        if (!_daKhoiTao) return;
        var bayGio = DateTime.Now;
        var motNgay = Ngay <= 1;
        if (Tab == 0) DungRaVao(bayGio, motNgay);
        else if (Tab == 1) DungNhatKy(bayGio, motNgay);
        else DungCanhBao(bayGio, motNgay);

        var chuaXem = _canhBao.Count(c => !c.DaXem);
        BadgeCanhBao = chuaXem > 0 ? $"{chuaXem} mới" : "";
        Trong = Tab switch { 0 => DongRaVao.Count == 0, 1 => DongNhatKy.Count == 0, _ => DongCanhBao.Count == 0 };
        LoiTrong = Tab switch { 0 => "Không có lượt ra vào nào", 1 => "Không có lệnh nào", _ => "Không có cảnh báo nào" };
    }

    // Khach/thanh vien khong co quyen: nhan rieng nhu thiet ke
    private static string KetQuaHien(DongRaVao d) =>
        d.CachMo == Models.CachMo.Face && d.KetQua == KetQuaRaVao.TuChoi && !d.NguoiLa
            ? "Không có quyền" : NhanLichSu.KetQuaRaVao(d.KetQua);

    private void DungRaVao(DateTime bayGio, bool motNgay)
    {
        var goc = _raVao.Where(d => Khop(CachMo, NhanLichSu.CachMo(d.CachMo))).ToList();
        NhanTatCa = $"Tất cả · {goc.Count}";
        NhanChip1 = $"Đã mở · {goc.Count(d => d.KetQua == KetQuaRaVao.Mo)}";
        NhanChip2 = $"Từ chối · {goc.Count(d => d.KetQua == KetQuaRaVao.TuChoi)}";
        var ds = goc.Where(d => TrangThai switch { 1 => d.KetQua == KetQuaRaVao.Mo, 2 => d.KetQua == KetQuaRaVao.TuChoi, _ => true });
        DongRaVao.Clear();
        foreach (var d in ds)
            DongRaVao.Add(new DongRaVaoHien(NhanLichSu.ThoiGian(d.ThoiGian, motNgay, bayGio), d.Nguoi,
                NhanLichSu.CachMo(d.CachMo), KetQuaHien(d), NhanLichSu.DoGiong(d.DoGiong),
                NhanLichSu.GhiChuRaVao(d), d.KetQua == KetQuaRaVao.Mo));
        ChanTrang = $"{DongRaVao.Count} lượt · mới nhất ở trên";
    }

    private void DungNhatKy(DateTime bayGio, bool motNgay)
    {
        var goc = _nhatKy.Where(d => Khop(Nguon, NhanLichSu.Nguon(d.Nguon)) && Khop(ThietBiChon, NhanLichSu.ThietBi(d.ThietBi))).ToList();
        bool Loi(DongNhatKy d) => d.KetQua is KetQuaLenh.Loi or KetQuaLenh.KhongPhanHoi;
        NhanTatCa = $"Tất cả · {goc.Count}";
        NhanChip1 = $"Thành công · {goc.Count(d => d.KetQua == KetQuaLenh.Ok)}";
        NhanChip2 = $"Bị chặn · {goc.Count(d => d.KetQua == KetQuaLenh.Chan)}";
        NhanChip3 = $"Lỗi · {goc.Count(Loi)}";
        var ds = goc.Where(d => TrangThai switch
        {
            1 => d.KetQua == KetQuaLenh.Ok, 2 => d.KetQua == KetQuaLenh.Chan, 3 => Loi(d), _ => true,
        });
        DongNhatKy.Clear();
        foreach (var d in ds)
            DongNhatKy.Add(new DongNhatKyHien(d.MaLenh, NhanLichSu.ThoiGian(d.ThoiGian, motNgay, bayGio),
                NhanLichSu.Nguon(d.Nguon), d.Nguoi, NhanLichSu.ThietBi(d.ThietBi), NhanLichSu.Lenh(d.Lenh),
                NhanLichSu.KetQuaLenh(d.KetQua), d.Ms?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "—", d.LyDo ?? "—", d.KetQua == KetQuaLenh.Ok,
                d.ThoiGian.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), d.ThoiGianPhanHoi?.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) ?? "—", d.KetQua == KetQuaLenh.Chan));
        ChiTiet = null;
        ChanTrang = XemTatCa ? $"{DongNhatKy.Count} lệnh · tính cả lệnh bị chặn" : $"{DongNhatKy.Count} lệnh của bạn";
        DungTheThongKe(goc, Loi);
    }

    private void DungTheThongKe(List<DongNhatKy> goc, Func<DongNhatKy, bool> loi)
    {
        TheLenhHomNay = goc.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        TheLenhChiTiet = $"{goc.Count(d => d.KetQua == KetQuaLenh.Ok)} thành công · {goc.Count(d => d.KetQua == KetQuaLenh.Chan)} bị chặn · {goc.Count(loi)} lỗi";
        string The(Func<DongNhatKy, bool> f) => NhanLichSu.TrungBinhGiay(goc, f) is { } g ? NhanLichSu.Giay(g) : "—";
        TheApp = The(d => d.Nguon == NguonLenh.Button);
        TheMat = The(d => d.Nguon == NguonLenh.Face && d.ThietBi == ThietBi.Cua);
        TheGiongNoi = The(d => d.Nguon == NguonLenh.Voice);
        TheTuXa = The(d => d.Nguon == NguonLenh.Remote);
    }

    private void DungCanhBao(DateTime bayGio, bool motNgay)
    {
        var goc = _canhBao.Where(c => Khop(Loai, NhanLichSu.Loai(c.Loai))).ToList();
        NhanTatCa = $"Tất cả · {goc.Count}";
        NhanChuaXem = $"Chưa xem · {goc.Count(c => !c.DaXem)}";
        DongCanhBao.Clear();
        foreach (var c in goc.Where(c => !ChiChuaXem || !c.DaXem))
            DongCanhBao.Add(new DongCanhBaoHien(c.Id, NhanLichSu.Loai(c.Loai), c.NoiDung,
                NhanLichSu.ThoiGian(c.ThoiGian, false, bayGio), c.DaXem));
        ChanTrang = $"{DongCanhBao.Count} cảnh báo · mới nhất ở trên";
    }
}
