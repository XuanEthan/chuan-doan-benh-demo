// Data/AppDbContext.cs
using hechuyengia.Models;
using hechuyengia.Models.DiseaseDiagnose;
using Microsoft.EntityFrameworkCore;

namespace hechuyengia.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> opt) : base(opt) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Doctor> Doctors => Set<Doctor>();
        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
        public DbSet<DiagnoseResult> DiagnoseResults => Set<DiagnoseResult>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // Email unique cho User
            mb.Entity<User>()
              .HasIndex(u => u.Email)
              .IsUnique();

            // User - Doctor (1-1), xoá User sẽ xoá luôn Doctor
            mb.Entity<Doctor>()
              .HasOne(d => d.User)
              .WithOne(u => u.Doctor)
              .HasForeignKey<Doctor>(d => d.UserId)
              .OnDelete(DeleteBehavior.Cascade);

            // Diagnosis - Patient (1-N), xoá Patient xoá luôn chẩn đoán
            mb.Entity<Diagnosis>()
              .HasOne(d => d.Patient)
              .WithMany(p => p.Diagnoses)
              .HasForeignKey(d => d.PatientId)
              .OnDelete(DeleteBehavior.Cascade);

            // Diagnosis - Doctor (1-N), không cho xoá Doctor nếu còn chẩn đoán
            mb.Entity<Diagnosis>()
              .HasOne(d => d.Doctor)
              .WithMany(doc => doc.Diagnoses)
              .HasForeignKey(d => d.DoctorId)
              .OnDelete(DeleteBehavior.Restrict);

            // NEW: cấu hình CCCD
            mb.Entity<Patient>()
              .Property(p => p.CitizenId)
              .HasMaxLength(12);

            // Unique index cho CitizenId, cho phép NULL (để không kẹt dữ liệu cũ).
            // SQL Server: dùng HasFilter. (Nếu dùng SQLite, bỏ HasFilter).
            mb.Entity<Patient>()
              .HasIndex(p => p.CitizenId)
              .IsUnique()
              .HasFilter("[CitizenId] IS NOT NULL");
        }
    }
}
