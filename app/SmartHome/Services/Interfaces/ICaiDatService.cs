using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

public interface ICaiDatService
{
    CaiDatNguoiDung Doc();

    void Luu(CaiDatNguoiDung caiDat);
}
