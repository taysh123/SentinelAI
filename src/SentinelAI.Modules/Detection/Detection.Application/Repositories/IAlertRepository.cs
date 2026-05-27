namespace Detection.Application.Repositories;

public interface IAlertRepository
{
    Task SaveAsync(NewAlertData alert, CancellationToken ct);
    Task<bool> DedupExistsAsync(string fingerprint, CancellationToken ct);
    Task SetDedupAsync(string fingerprint, CancellationToken ct);
}

public sealed record NewAlertData(
    Guid Id,
    Guid? RuleId,
    Guid AgentId,
    string AlertType,
    string Title,
    string Description,
    int Severity,
    string[] MitreTechniques,
    string Fingerprint,
    string? SourceIp,
    string? SourceUser,
    DateTimeOffset CreatedAt);
