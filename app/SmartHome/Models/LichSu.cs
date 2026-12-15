namespace SmartHome.Models;

// Bo loc nap tu CSDL: khoang ngay [Tu, Den) va (neu co) mot nguoi. Cac loc con lai loc trong bo nho.
public sealed record BoLocLichSu(DateTime Tu, DateTime Den, int? NguoiDungId);

// Mot nguoi trong o loc "Nguoi". Id null = tat ca.
public sealed record NguoiLoc(int? Id, string Ten)
{
    // Hien ten tren o chon
    public override string ToString() => Ten;
}

public sealed record DongRaVao(
    DateTime ThoiGian, string Nguoi, CachMo CachMo, KetQuaRaVao KetQua, double? DoGiong, bool NguoiLa);

public sealed record DongNhatKy(
    string MaLenh, DateTime ThoiGian, NguonLenh Nguon, string Nguoi, ThietBi ThietBi,
    string Lenh, KetQuaLenh KetQua, int? Ms, string? LyDo, DateTime? ThoiGianPhanHoi = null);
