using Marcel.Application.DTOs.Leave;

namespace Marcel.Application.Interfaces;

public interface ILeaveService
{
    Task<LeaveRequestDto> CreateRequestAsync(Guid userId, CreateLeaveRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<LeaveRequestDto>> GetMyRequestsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<LeaveRequestDto>> GetPendingRequestsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> ApproveAsync(Guid userId, Guid leaveRequestId, LeaveDecisionDto request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> DenyAsync(Guid userId, Guid leaveRequestId, LeaveDecisionDto request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> CancelAsync(Guid userId, Guid leaveRequestId, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<LeaveBalanceDto>> GetMyBalancesAsync(Guid userId, CancellationToken cancellationToken = default);
}
