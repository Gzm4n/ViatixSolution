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
        public DbSet<TripMember> TripMembers { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Sembrar Viaje de prueba
            modelBuilder.Entity<Trip>().HasData(
                new Trip 
                { 
                    Id = 1, 
                    Destination = "Miami, USA", 
                    StartDate = new DateTime(2026, 5, 15), 
                    EndDate = new DateTime(2026, 5, 22), 
                    Status = "Planificado",
                    InviteCode = "MIA123"
                }
            );

            // 2. Sembrar Alojamientos asociados al Viaje 1
            modelBuilder.Entity<Accommodation>().HasData(
                new Accommodation { Id = 1, Name = "Loft Moderno Downtown", Location = "Miami", PricePerNight = 120.50m, ImageUrl = "https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?w=500", DeepLinkUrl = "https://www.airbnb.com", TripId = 1, IsSelected = true },
                new Accommodation { Id = 2, Name = "Hostal El Viajero", Location = "Miami Beach", PricePerNight = 45.00m, ImageUrl = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500", DeepLinkUrl = "https://www.booking.com", TripId = 1, IsSelected = false },
                new Accommodation { Id = 3, Name = "Villa Resort Playa", Location = "Key Biscayne", PricePerNight = 350.00m, ImageUrl = "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500", DeepLinkUrl = "https://www.booking.com", TripId = 1, IsSelected = false }
            );

            // 3. Sembrar Transportes de prueba para el Viaje 1 (Coincidiendo con Figma)
            modelBuilder.Entity<Transport>().HasData(
                new Transport 
                { 
                    Id = 1, 
                    Type = "Avión (BOG -> MIA)", 
                    Provider = "Avianca", 
                    Price = 450.00m, 
                    DepartureTime = new DateTime(2026, 5, 15, 8, 30, 0), 
                    TripId = 1 
                },
                new Transport 
                { 
                    Id = 2, 
                    Type = "Bus (Miami -> Orlando)", 
                    Provider = "Greyhound", 
                    Price = 35.00m, 
                    DepartureTime = new DateTime(2026, 5, 18, 14, 0, 0), 
                    TripId = 1 
                },
                new Transport 
                { 
                    Id = 3, 
                    Type = "Auto (Aeropuerto Orlando)", 
                    Provider = "Hertz", 
                    Price = 280.00m, 
                    DepartureTime = new DateTime(2026, 5, 20, 17, 0, 0), 
                    TripId = 1 
                }
            );

            // 4. Sembrar Gastos de prueba para el Viaje 1 (Coincidiendo con Figma)
            modelBuilder.Entity<Expense>().HasData(
                new Expense 
                { 
                    Id = 1, 
                    Description = "Vuelo BOG -> MIA (Sarah)", 
                    Amount = 450.00m, 
                    Date = new DateTime(2026, 5, 15), 
                    PaidBy = "Sarah M.", 
                    TripId = 1 
                },
                new Expense 
                { 
                    Id = 2, 
                    Description = "Depósito Airbnb", 
                    Amount = 480.00m, 
                    Date = new DateTime(2026, 5, 16), 
                    PaidBy = "John D.", 
                    TripId = 1 
                },
                new Expense 
                { 
                    Id = 3, 
                    Description = "Cena Grupal - La Piccola", 
                    Amount = 180.00m, 
                    Date = new DateTime(2026, 5, 17), 
                    PaidBy = "Sarah M.", 
                    TripId = 1 
                },
                new Expense 
                { 
                    Id = 4, 
                    Description = "Renta de Auto (Hertz)", 
                    Amount = 280.00m, 
                    Date = new DateTime(2026, 5, 18), 
                    PaidBy = "Emma L.", 
                    TripId = 1 
                }
            );

            // 5. Sembrar Miembros de Viajes
            modelBuilder.Entity<TripMember>().HasData(
                new TripMember { Id = 1, TripId = 1, UserId = 1, Role = "Admin" },
                new TripMember { Id = 2, TripId = 1, UserId = 2, Role = "Editor" }
            );
        }
    }
}
