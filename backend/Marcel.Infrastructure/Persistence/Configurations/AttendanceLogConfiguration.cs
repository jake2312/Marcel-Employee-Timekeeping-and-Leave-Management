using Marcel.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marcel.Infrastructure.Persistence.Configurations;

public class AttendanceLogConfiguration : IEntityTypeConfiguration<AttendanceLog>
{
    public void Configure(EntityTypeBuilder<AttendanceLog> builder)
    {
        builder.ToTable("AttendanceLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Method).HasMaxLength(30).IsRequired();
        builder.Property(x => x.DeviceInfo).HasMaxLength(200);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasOne(x => x.Employee)
            .WithMany(x => x.AttendanceLogs)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Session)
            .WithMany(x => x.Logs)
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.EmployeeId, x.TimestampUtc });
        builder.HasIndex(x => new { x.SessionId, x.EventType });
    }
}
