namespace SmartHome.Models;

// Ket qua mot lan bat/tat den, quat qua bo dieu phoi.
// DaXacNhan: ESP32 bao state dung nhu lenh. DaSan: thiet bi dang o dung trang thai do tu truoc (firmware khong bao lai).
// KhongPhanHoi: da gui nhung het gio cho. DaGui: che do mock khi ESP32 offline, khong ai xac nhan.
public enum KetQuaDieuKhien { DaGui, KhongCoQuyen, MatKetNoi, KhongHopLe, QuatBiKhoa, DaXacNhan, DaSan, KhongPhanHoi }

// ESP32 vua bao trang thai den/quat tren topic state
public sealed record TrangThaiMoi(ThietBi ThietBi, bool Bat);

// NguoiDungId / VaiTro lay tu phien dang nhap; TenDangNhap di vao truong "by"
public sealed record YeuCauDieuKhien(
    int NguoiDungId, string TenDangNhap, VaiTro VaiTro, ThietBi ThietBi, bool Bat, NguonLenh Nguon);
