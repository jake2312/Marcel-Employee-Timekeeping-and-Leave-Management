using System.Text.Json;
using Marcel.Application.Common;
using Marcel.Application.Interfaces;
using Marcel.Infrastructure.Persistence;

namespace Marcel.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly MarcelDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public AuditService(MarcelDbContext dbContext, ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task WriteAsync(
        string action,
        string entityName,
        string entityId,
        object? before,
        object? after,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var currentUser = _currentUserService.GetCurrentUser();

        _dbContext.AuditLogs.Add(new()
        {
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            ActorUserId = currentUser.UserId == Guid.Empty ? null : currentUser.UserId.ToString(),
            ActorEmployeeId = currentUser.EmployeeId,
            BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
            AfterJson = after is null ? null : JsonSerializer.Serialize(after),
            MetadataJson = metadata,
            TimestampUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
