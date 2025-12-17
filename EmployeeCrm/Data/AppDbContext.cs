using EmployeeCrm.Models;
using EmployeeCrm.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EmployeeCrm.Data
{
    public class AppDbContext : DbContext

    {
        public AppDbContext(DbContextOptions options) : base(options)
        {
        }


       public DbSet<Department> Departments { get; set; }
       public DbSet<Employee> Employees { get; set; }
       public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Employee>(e =>
            {
                e.ToTable("Employees");
                e.HasKey(x => x.Id);
                e.Property(x => x.FirstName).IsRequired().HasMaxLength(ValidationLenghts.Name);
                e.Property(x => x.LastName).IsRequired().HasMaxLength(ValidationLenghts.Name);
                e.Property(x => x.Email).IsRequired().HasMaxLength(ValidationLenghts.Email);
                e.Property(x => x.Phone).HasMaxLength(ValidationLenghts.Phone);
                e.Property(x => x.EmpTitle).HasConversion<string>().HasMaxLength(ValidationLenghts.Title);
                e.Property(x => x.IsActive).HasDefaultValue(true);
                e.Property(x => x.Gender).IsRequired().HasConversion<string>().HasMaxLength(ValidationLenghts.Gender);
                e.Property(x => x.CreatedAt);
                e.HasOne(x=> x.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(x=> x.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);
                e.HasIndex(x => new { x.LastName, x.FirstName });
            });
            modelBuilder.Entity<Department>(d =>
            {
                d.ToTable("Departments");
                d.HasKey(x=> x.Id);
                d.Property(x => x.Name).IsRequired().HasMaxLength(ValidationLenghts.Name);
                d.Property(x => x.IsActive).HasDefaultValue(true);
                d.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            });

            modelBuilder.Entity<User>(u =>
            {
                u.ToTable("Users");
                u.HasKey(x => x.Id);
                u.Property(x => x.UserName).IsRequired().HasMaxLength(100);
                u.Property(x => x.PasswordHash).IsRequired().HasMaxLength(256);
                u.Property(x => x.Role).IsRequired().HasMaxLength(50);
                u.Property(x => x.IsActive).HasDefaultValue(true);
                u.Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                u.HasIndex(x => x.UserName).IsUnique();
            });

            // Seed admin user (password: admin123) using a simple SHA256 hash (for demo; replace with stronger hash in prod)
            var adminHash = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("admin123")));
            modelBuilder.Entity<User>().HasData(new User
            {
                Id = 1,
                UserName = "admin",
                PasswordHash = adminHash,
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
        }   
        }
        }
    

