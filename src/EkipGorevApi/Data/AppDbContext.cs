using EkipGorevApi.Models;
using Microsoft.EntityFrameworkCore;

namespace EkipGorevApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<SubTask> SubTasks => Set<SubTask>();
    public DbSet<StatusChange> StatusChanges => Set<StatusChange>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Name).HasMaxLength(100);
            user.HasData(
                new User { Id = 1, Name = "Ayşe", Role = UserRole.Admin },
                new User { Id = 2, Name = "Mehmet", Role = UserRole.Member },
                new User { Id = 3, Name = "Zeynep", Role = UserRole.Member },
                new User { Id = 4, Name = "Can", Role = UserRole.Member });
        });

        modelBuilder.Entity<TaskItem>(task =>
        {
            task.Property(t => t.Title).HasMaxLength(200);
            task.Property(t => t.Description).HasMaxLength(2000);
 
            // Rapor sorgusunun okuduğu bütün sütunları içerir, tabloya ayrıca gidilmez.
            // İlk iki sütun, aktif görev sınırı kontrolünü de hızlandırır.
            task.HasIndex(t => new { t.AssigneeId, t.Status, t.DueDate, t.CompletedAt, t.StartedAt });

            // Görevi olan bir kullanıcı yanlışlıkla silinemesin.
            task.HasOne(t => t.Assignee)
                .WithMany()
                .HasForeignKey(t => t.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SubTask>().Property(s => s.Title).HasMaxLength(200);

        modelBuilder.Entity<StatusChange>()
            .HasOne(c => c.ChangedByUser)
            .WithMany()
            .HasForeignKey(c => c.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
