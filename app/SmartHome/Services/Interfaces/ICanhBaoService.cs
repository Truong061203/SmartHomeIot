using SmartHome.Models;

namespace SmartHome.Services.Interfaces;

// Theo doi gas, dot nhap, nguoi la, ESP32 offline: ghi bang canh_bao va bao cho Shell hien popup
public interface ICanhBaoService
{
    // Canh bao gas chua het, de Shell mo sau van hien; null khi khong co
    CanhBao? GasDangBao { get; }

    // Co canh bao can hien (goi tu thread nen)
    event EventHandler<CanhBao>? CoCanhBao;

    // Het canh bao: gas roi CANH_BAO, hoac ESP32 online lai (goi tu thread nen)
    event EventHandler<LoaiCanhBao>? HetCanhBao;
}
