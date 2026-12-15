using SmartHome.Models;
using SmartHome.Services.Interfaces;

namespace SmartHome.Services.Security;

public sealed class PhienDangNhap : IPhienDangNhap
{
    public NguoiDungPhien? HienTai { get; private set; }

    public event EventHandler? ThayDoi;

    public void Dat(NguoiDungPhien? nguoiDung)
    {
        HienTai = nguoiDung;
        ThayDoi?.Invoke(this, EventArgs.Empty);
    }
}
