namespace SmartHome.Services.Interfaces;

public interface ILoaService
{
    Task PhatAsync(IReadOnlyList<string> cacDoan, CancellationToken ct);
}
