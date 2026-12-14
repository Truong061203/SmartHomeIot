namespace SmartHome.Models;

// ChiSo: thu tu trong Windows (DirectShow), co the doi khi cam/rut; DuongDan: dinh danh co dinh cua thiet bi
public sealed record WebcamTimThay(int ChiSo, string Ten, string DuongDan);

public sealed record DoPhanGiai(int Rong, int Cao)
{
    public long SoDiem => (long)Rong * Cao;

    public override string ToString() => $"{Rong} × {Cao}";
}

// Thong tin file video/anh test doc duoc truoc khi them
public sealed record ThongTinFile(int Rong, int Cao, double Fps, TimeSpan ThoiLuong);
