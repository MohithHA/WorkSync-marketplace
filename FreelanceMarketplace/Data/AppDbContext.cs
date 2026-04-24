using FreelanceMarketplace.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceMarketplace.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<JobApplication> JobApplications { get; set; }
        public DbSet<Payment> Payments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<JobApplication>()
                .HasOne(j => j.Freelancer)
                .WithMany()
                .HasForeignKey(j => j.FreelancerId)
                .OnDelete(DeleteBehavior.NoAction);

            // 🚀 THESE MUST BE HERE because your DB uses NVARCHAR for these fields
            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasConversion<string>();

            modelBuilder.Entity<Job>()
                .Property(j => j.Status)
                .HasConversion<string>();

            modelBuilder.Entity<User>()
                .Property(u => u.Category)
                .HasConversion<string>();
        }
    }
}