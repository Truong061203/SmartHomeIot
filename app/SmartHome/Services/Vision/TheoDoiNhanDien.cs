using SmartHome.Models;

namespace SmartHome.Services.Vision;

// Dem khung lien tiep: cung mot nguoi khop du soKhungLienTiep khung -> NhanRa;
// khong khop ai du soKhungNguoiLa khung -> NguoiLa;
// khong chac la ai du soKhungLienTiep khung -> SatNguoiKhac / TrungHoSo. Mat mat hoac doi nguoi thi dem lai.
public sealed class TheoDoiNhanDien(int soKhungLienTiep, int soKhungNguoiLa)
{
    // Doi duoc khi dang chay (man Cai dat)
    public int SoKhungLienTiep { get; set; } = soKhungLienTiep;

    private int? _nguoiDangXet;
    private int _demKhop;
    private int _demNguoiLa;
    private int _demKhongChac;

    // soKhop null = khung khong co mat (hoac khong lay duoc embedding)
    public TrangThaiNhanDien CapNhat(KetQuaSoKhop? soKhop)
    {
        if (soKhop is null)
        {
            DatLai();
            return TrangThaiNhanDien.KhongCoMat;
        }
        if (soKhop.Khop && soKhop.NguoiDungId is int id)
        {
            _demNguoiLa = 0;
            _demKhongChac = 0;
            _demKhop = _nguoiDangXet == id ? _demKhop + 1 : 1;
            _nguoiDangXet = id;
            return _demKhop >= SoKhungLienTiep ? TrangThaiNhanDien.NhanRa : TrangThaiNhanDien.DangXet;
        }
        _nguoiDangXet = null;
        _demKhop = 0;
        if (soKhop.LyDo != LyDoKhongChon.Khong)
        {
            _demNguoiLa = 0;
            if (++_demKhongChac < SoKhungLienTiep) return TrangThaiNhanDien.DangXet;
            return soKhop.LyDo == LyDoKhongChon.TrungHoSo ? TrangThaiNhanDien.TrungHoSo : TrangThaiNhanDien.SatNguoiKhac;
        }
        _demKhongChac = 0;
        _demNguoiLa++;
        return _demNguoiLa >= soKhungNguoiLa ? TrangThaiNhanDien.NguoiLa : TrangThaiNhanDien.DangXet;
    }

    public void DatLai()
    {
        _nguoiDangXet = null;
        _demKhop = 0;
        _demNguoiLa = 0;
        _demKhongChac = 0;
    }
}
