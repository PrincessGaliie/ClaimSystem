using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ClaimSystem.Models;

namespace ClaimSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Lecturer> Lecturers { get; set; } = null!;
        public DbSet<Claim> Claims { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure Lecturer entity
            builder.Entity<Lecturer>(entity =>
            {
                entity.HasIndex(l => l.Email).IsUnique();
                entity.HasIndex(l => l.LecturerId).IsUnique();
                entity.Property(l => l.HourlyRate).HasPrecision(18, 2);
            });

            // Configure Claim entity
            builder.Entity<Claim>(entity =>
            {
                entity.HasIndex(c => c.ClaimReference).IsUnique();
                entity.Property(c => c.HoursWorked).HasPrecision(18, 2);
                entity.Property(c => c.HourlyRate).HasPrecision(18, 2);
                entity.Property(c => c.TotalAmount).HasPrecision(18, 2);

                // Relationship
                entity.HasOne(c => c.Lecturer)
                      .WithMany(l => l.Claims)
                      .HasForeignKey(c => c.LecturerId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure ApplicationUser entity
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Role).IsRequired().HasMaxLength(20);
            });
        }

        // Automation: Auto-calculate total amount before saving claims
        public override int SaveChanges()
        {
            CalculateClaimTotals();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            CalculateClaimTotals();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void CalculateClaimTotals()
        {
            var claims = ChangeTracker.Entries<Claim>()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
                .Select(e => e.Entity);

            foreach (var claim in claims)
            {
                claim.CalculateTotalAmount();
            }
        }
    }
}