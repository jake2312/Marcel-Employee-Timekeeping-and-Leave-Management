namespace Marcel.Application.Interfaces;

public interface IAuditService
{
    Task WriteAsync(
        string action,
        string entityName,
        string entityId,
        object? before,
        object? after,
        string? metadata = null,
        CancellationToken cancellationToken = default);
}
