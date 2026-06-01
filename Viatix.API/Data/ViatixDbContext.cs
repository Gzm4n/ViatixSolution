using Microsoft.EntityFrameworkCore;
using Viatix.Core.Entities;

namespace Viatix.API.Data
{
    public class ViatixDbContext : DbContext
    {
        public ViatixDbContext (DbContextOptions<ViatixDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Trip> Trips { get; set; }
        public DbSet<Accommodation> Accommodations { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<Transport> Transports { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Insertamos datos de prueba automáticamente
            modelBuilder.Entity<Accommodation>().HasData(
                new Accommodation { Id = 1, Name = "Hotel Quito Elegante", Location = "Quito", PricePerNight = 120.50m, ImageUrl = "https://via.placeholder.com/150", DeepLinkUrl = "https://www.booking.com" },
                new Accommodation { Id = 2, Name = "Hostal El Viajero", Location = "Cuenca", PricePerNight = 45.00m, ImageUrl = "https://via.placeholder.com/150", DeepLinkUrl = "https://www.booking.com" },
                new Accommodation { Id = 3, Name = "Viatix Resort", Location = "Galápagos", PricePerNight = 350.00m, ImageUrl = "https://via.placeholder.com/150", DeepLinkUrl = "https://www.booking.com" }
            );
        }
    }
}
