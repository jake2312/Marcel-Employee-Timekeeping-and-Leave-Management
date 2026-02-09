namespace Marcel.Application.Interfaces;

public interface IJwtTokenService
{
    Task<(string token, DateTime expiresAtUtc)> GenerateTokenAsync(Guid userId, string email, IEnumerable<string> roles, Guid? employeeId, CancellationToken cancellationToken = default);
}
