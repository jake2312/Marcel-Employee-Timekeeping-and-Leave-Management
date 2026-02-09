using Marcel.Domain.Enums;

namespace Marcel.Infrastructure.Options;

public class LeaveWorkflowOptions
{
    public const string SectionName = "LeaveWorkflow";

    public LeaveApprovalMode ApprovalMode { get; set; } = LeaveApprovalMode.TwoStep;
}
