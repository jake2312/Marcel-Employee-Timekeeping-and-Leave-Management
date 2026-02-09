using Marcel.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marcel.Infrastructure.Persistence.Configurations;

public class AttendanceSessionConfiguration : IEntityTypeConfiguration<AttendanceSession>
{
    public void Configure(EntityTypeBuilder<AttendanceSession> builder)
    {
        builder.ToTable("AttendanceSessions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Method).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ClockInDeviceInfo).HasMaxLength(200);
        builder.Property(x => x.ClockOutDeviceInfo).HasMaxLength(200);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.ClosedReason).HasMaxLength(200);

        builder.HasOne(x => x.Employee)
            .WithMany(x => x.AttendanceSessions)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.EmployeeId, x.WorkDate });
        builder.HasIndex(x => new { x.EmployeeId, x.Status });
        builder.HasIndex(x => x.ClockInUtc);
    }
}
