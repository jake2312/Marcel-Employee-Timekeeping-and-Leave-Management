using Marcel.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marcel.Infrastructure.Persistence.Configurations;

public class LeaveApprovalConfiguration : IEntityTypeConfiguration<LeaveApproval>
{
    public void Configure(EntityTypeBuilder<LeaveApproval> builder)
    {
        builder.ToTable("LeaveApprovals");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Comments).HasMaxLength(500);

        builder.HasOne(x => x.LeaveRequest)
            .WithMany(x => x.Approvals)
            .HasForeignKey(x => x.LeaveRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ApproverEmployee)
            .WithMany()
            .HasForeignKey(x => x.ApproverEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.LeaveRequestId, x.Step }).IsUnique();
        builder.HasIndex(x => x.ApproverEmployeeId);
    }
}
