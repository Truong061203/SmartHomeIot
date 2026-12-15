namespace SmartHome.Models;

// Ket qua mot lan bat/tat den, quat qua bo dieu phoi
public enum KetQuaDieuKhien { DaGui, KhongCoQuyen, MatKetNoi, KhongHopLe, QuatBiKhoa }

// NguoiDungId / VaiTro lay tu phien dang nhap; TenDangNhap di vao truong "by"
public sealed record YeuCauDieuKhien(
    int NguoiDungId, string TenDangNhap, VaiTro VaiTro, ThietBi ThietBi, bool Bat, NguonLenh Nguon);
