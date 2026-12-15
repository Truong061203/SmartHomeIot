namespace SmartHome.Models;

// Doc tu muc "Mqtt" trong appsettings.json. Broker Mosquitto chay tren chinh laptop (CLAUDE.md goc muc 3).
public sealed class CauHinhMqtt
{
    public string BrokerIp { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 1883;
    public string ClientId { get; set; } = "smarthome-app";
    // Cho home/cua/ketqua toi da bao lau sau khi gui lenh mo cua
    public int ChoPhanHoiMs { get; set; } = 3000;
}
