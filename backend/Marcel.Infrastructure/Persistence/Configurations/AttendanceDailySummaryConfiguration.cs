using Marcel.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marcel.Infrastructure.Persistence.Configurations;

public class AttendanceDailySummaryConfiguration : IEntityTypeConfiguration<AttendanceDailySummary>
{
    public void Configure(EntityTypeBuilder<AttendanceDailySummary> builder)
    {
        builder.ToTable("AttendanceDailySummaries");
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Employee)
            .WithMany(x => x.AttendanceDailySummaries)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.EmployeeId, x.WorkDate }).IsUnique();
        builder.HasIndex(x => x.WorkDate);
    }
}
