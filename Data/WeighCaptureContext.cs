using Microsoft.EntityFrameworkCore;
using TesthousApp.Models;

namespace TesthousApp.Data
{
    public class WeighCaptureContext : DbContext
    {
        public DbSet<Transfer> Transfers { get; set; }
        public DbSet<EmailHistory> EmailHistories { get; set; }
        public DbSet<SmtpSetting> SmtpSettings { get; set; }
        public DbSet<SecondReading> SecondReadings { get; set; }
        public DbSet<TestHouse> TestHouses { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Shift> Shifts { get; set; }
        public DbSet<ShiftLog> ShiftLogs { get; set; }
        public DbSet<User> Users { get; set; }

        public WeighCaptureContext(DbContextOptions<WeighCaptureContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Transfer table
            modelBuilder.Entity<Transfer>(entity =>
            {
                entity.ToTable("Transfers");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id)
                    .HasColumnName("TransfreId")
                    .HasDefaultValueSql("NEWID()")
                    .ValueGeneratedOnAdd();
                entity.Property(e => e.OrderName).IsRequired();
                entity.Property(e => e.TransferDate).IsRequired();
            });

            // Configure EmailHistory table
            modelBuilder.Entity<EmailHistory>(entity =>
            {
                entity.ToTable("EmailHistories");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RecipientEmail).IsRequired();
            });

            // Configure SmtpSettings table
            modelBuilder.Entity<SmtpSetting>(entity =>
            {
                entity.ToTable("SmtpSettings");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SmtpServer).IsRequired();
                entity.Property(e => e.SmtpPort).IsRequired();
                entity.Property(e => e.FromEmail).IsRequired();
                entity.Property(e => e.FromName).IsRequired();
            });

            // Configure TestHouse table
            modelBuilder.Entity<TestHouse>(entity =>
            {
                entity.ToTable("TestHouses");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.TransferId);
                entity.HasOne(e => e.TransferSummary)
                    .WithMany(t => t.TransferItems)
                    .HasForeignKey(e => e.TransferId)
                    .HasPrincipalKey(t => t.Id)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("tblProduct");
                entity.HasNoKey();
                entity.Property(e => e.ProductCode).HasColumnName("code");
                entity.Property(e => e.Size).HasColumnName("size");
            });

            // Configure Shift table
            modelBuilder.Entity<Shift>(entity =>
            {
                entity.ToTable("Shifts");
                entity.HasKey(e => e.ShiftName);
                entity.Property(e => e.StartTime).IsRequired();
                entity.Property(e => e.EndTime).IsRequired();
            });

            // Configure ShiftLog table
            modelBuilder.Entity<ShiftLog>(entity =>
            {
                entity.ToTable("ShiftLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UserId).IsRequired();
                entity.Property(e => e.ShiftName).IsRequired();
                entity.Property(e => e.StartTime).IsRequired();
            });

            // Configure User table (THusers)
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("THusers");
                entity.HasKey(e => e.UserId);
                entity.Property(e => e.Username).IsRequired();
                entity.HasIndex(e => e.Username).IsUnique();
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.FullName).IsRequired();
                entity.Property(e => e.UserRole)
                    .HasMaxLength(50)
                    .HasDefaultValue("User");
                entity.Property(e => e.IsAdmin).HasDefaultValue(false);
            });
        }
    }
}
