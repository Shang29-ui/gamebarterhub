using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SafeSkies.Models
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<WeatherAlert> WeatherAlerts { get; set; }
        // You can add DbSet<T> properties here if needed

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<WeatherAlert>().HasData(
                new WeatherAlert
                {
                    Id = 1,
                    Location = "Manila",
                    Severity = "High",
                    Message = "Heavy rainfall expected. Stay indoors.",
                    Timestamp = DateTime.Now
                },
                new WeatherAlert
                {
                    Id = 2,
                    Location = "Zambales",
                    Severity = "Moderate",
                    Message = "Strong winds near coastal areas.",
                    Timestamp = DateTime.Now
                }
            );
        }
    }
}