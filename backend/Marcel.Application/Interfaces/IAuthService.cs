using Marcel.Application.DTOs.Auth;

namespace Marcel.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<LoginResponseDto> RefreshAsync(string accessToken, CancellationToken cancellationToken = default);
}
