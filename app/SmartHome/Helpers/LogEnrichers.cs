using Serilog.Core;
using Serilog.Events;

namespace SmartHome.Helpers;

/// <summary>Che bi mat trong moi thuoc tinh cua dong log truoc khi ghi file.</summary>
public sealed class CheBiMatEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        foreach (var (ten, giaTri) in logEvent.Properties.ToList())
        {
            var daChe = Che(ten, giaTri);
            if (!ReferenceEquals(daChe, giaTri))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(ten, daChe));
            }
        }
    }

    // Tra ve dung doi tuong cu neu khong co gi can che.
    private static LogEventPropertyValue Che(string ten, LogEventPropertyValue giaTri)
    {
        if (CheBiMatLog.LaTenNhayCam(ten))
        {
            return new ScalarValue(CheBiMatLog.ThayThe);
        }

        switch (giaTri)
        {
            case ScalarValue { Value: string chuoi }:
                string moi = CheBiMatLog.Che(chuoi);
                return moi == chuoi ? giaTri : new ScalarValue(moi);

            case StructureValue cauTruc:
                var thuocTinh = cauTruc.Properties.Select(p => new LogEventProperty(p.Name, Che(p.Name, p.Value))).ToList();
                bool coDoi = thuocTinh.Zip(cauTruc.Properties).Any(c => !ReferenceEquals(c.First.Value, c.Second.Value));
                return coDoi ? new StructureValue(thuocTinh, cauTruc.TypeTag) : giaTri;

            case SequenceValue day:
                var phanTu = day.Elements.Select(p => Che(string.Empty, p)).ToList();
                return phanTu.Zip(day.Elements).Any(c => !ReferenceEquals(c.First, c.Second)) ? new SequenceValue(phanTu) : giaTri;

            default:
                return giaTri;
        }
    }
}

/// <summary>
/// Lay ten ma su kien (EventId.Name) thanh thuoc tinh MaSuKien dang "[CUA_MO] " de in trong mau dong log.
/// Dong khong co ma thi MaSuKien rong.
/// </summary>
public sealed class MaSuKienEnricher : ILogEventEnricher
{
    public const string TenThuocTinh = "MaSuKien";

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);

        string ma = string.Empty;
        if (logEvent.Properties.TryGetValue("EventId", out var eventId) && eventId is StructureValue cauTruc)
        {
            var ten = cauTruc.Properties.FirstOrDefault(p => p.Name == "Name")?.Value as ScalarValue;
            if (ten?.Value is string chuoi && chuoi.Length > 0)
            {
                ma = "[" + chuoi + "] ";
            }
        }

        logEvent.AddOrUpdateProperty(new LogEventProperty(TenThuocTinh, new ScalarValue(ma)));
    }
}
