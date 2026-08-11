using Microsoft.EntityFrameworkCore;

namespace StaffSchedule.Schedule.Api.Data;

public class ScheduleDbContext(DbContextOptions<ScheduleDbContext> options) : DbContext(options)
{
    public DbSet<ScheduleEntry> ScheduleEntries => Set<ScheduleEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ScheduleEntry>(entity =>
        {
            entity.ToTable("ScheduleEntries");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Notes).HasMaxLength(250);

            // One person can hold at most one morning and one evening shift per day.
            entity.HasIndex(e => new { e.EmployeeId, e.WorkDate, e.ShiftType })
                  .IsUnique()
                  .HasDatabaseName("IX_ScheduleEntries_Employee_Date_Shift");

            // The weekly grid and all reports filter by date range first.
            entity.HasIndex(e => e.WorkDate);

            entity.Ignore(e => e.Hours);
        });
    }
}
