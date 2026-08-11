using Microsoft.EntityFrameworkCore;

namespace StaffSchedule.Employee.Api.Data;

public class EmployeeDbContext(DbContextOptions<EmployeeDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Code).HasMaxLength(20).IsRequired();
            entity.HasIndex(e => e.Code).IsUnique();

            entity.Property(e => e.FullName).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.Role).HasMaxLength(20).IsRequired();

            entity.HasIndex(e => e.DisplayOrder);

            entity.HasOne(e => e.UserAccount)
                  .WithOne(u => u.Employee)
                  .HasForeignKey<UserAccount>(u => u.EmployeeId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("UserAccounts");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Username).HasMaxLength(80).IsRequired();
            entity.HasIndex(u => u.Username).IsUnique();

            entity.Property(u => u.PasswordHash).HasMaxLength(400).IsRequired();
        });
    }
}
