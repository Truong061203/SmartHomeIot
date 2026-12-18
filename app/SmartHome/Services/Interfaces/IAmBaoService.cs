namespace SmartHome.Services.Interfaces;

// Tieng bip canh bao tren loa laptop. May khong co loa thi chi ghi log.
public interface IAmBaoService
{
    // Keu lap den khi goi Tat (gas)
    void KeuLap();

    // Keu mot hoi ngan roi tu het (dot nhap); dang keu lap thi bo qua
    void KeuMotLan();

    void Tat();
}
