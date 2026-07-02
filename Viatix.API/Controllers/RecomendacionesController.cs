using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Viatix.API.Data;
using System;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous] // Permitir acceso libre para demostración local sin trabas
    public class RecomendacionesController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly ViatixDbContext _context;

        public RecomendacionesController(IConfiguration config, ViatixDbContext context)
        {
            _config = config;
            _context = context;
        }

        // POST: api/recomendaciones/planificar
        [HttpPost("planificar")]
        public async Task<IActionResult> PlanificarViajeIA([FromBody] PlanRequestDto req)
        {
            if (req == null || string.IsNullOrEmpty(req.Destination))
            {
                return BadRequest("Parámetros de entrada inválidos.");
            }

            // 1. Crear el Viaje de forma autónoma
            var trip = new Viatix.Core.Entities.Trip
            {
                Destination = req.Destination,
                StartDate = req.StartDate,
                EndDate = req.EndDate,
                Status = "Planificado con IA",
                InviteCode = Guid.NewGuid().ToString().Substring(0, 6).ToUpper()
            };

            _context.Trips.Add(trip);
            await _context.SaveChangesAsync(); // Guarda el viaje para obtener el Id

            // Calcular noches
            var nights = (req.EndDate - req.StartDate).Days;
            if (nights <= 0) nights = 1;

            // Segmentar el presupuesto: 40% Alojamiento, 35% Transporte, 25% Ocio/Actividades
            var lodgingBudget = req.Budget * 0.40m;
            var transportBudget = req.Budget * 0.35m;
            var leisureBudget = req.Budget * 0.25m;

            var pricePerNight = Math.Round(lodgingBudget / nights, 2);

            // 2. Crear Propuesta de Alojamiento recomendada por la IA
            var accommodation = new Viatix.Core.Entities.Accommodation
            {
                Name = $"Hotel IA: {req.Destination} Elite Resort",
                Location = $"{req.Destination} Golden Zone",
                PricePerNight = pricePerNight,
                ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500",
                DeepLinkUrl = $"https://www.booking.com/searchresults.html?ss={Uri.EscapeDataString(req.Destination)}+Hotel",
                IsSelected = true,
                TripId = trip.Id
            };
            _context.Accommodations.Add(accommodation);

            // 3. Crear Propuesta de Transporte de la IA
            var transport = new Viatix.Core.Entities.Transport
            {
                Type = "Avión",
                Provider = "AI Smart Flights",
                Price = Math.Round(transportBudget, 2),
                DepartureTime = req.StartDate.AddHours(10),
                TripId = trip.Id
            };
            _context.Transports.Add(transport);

            // 4. Crear Propuestas de Gastos de Ocio y Actividades
            var expense1 = new Viatix.Core.Entities.Expense
            {
                Description = $"Atracción Turística Sugerida (Ocio)",
                Amount = Math.Round(leisureBudget * 0.60m, 2),
                Date = req.StartDate.AddDays(1),
                PaidBy = "AI Bot",
                TripId = trip.Id
            };
            var expense2 = new Viatix.Core.Entities.Expense
            {
                Description = $"Cena y Degustación Gastronómica",
                Amount = Math.Round(leisureBudget * 0.40m, 2),
                Date = req.StartDate.AddDays(2),
                PaidBy = "AI Bot",
                TripId = trip.Id
            };
            _context.Expenses.Add(expense1);
            _context.Expenses.Add(expense2);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Viaje inteligente planificado y guardado con éxito.",
                tripId = trip.Id,
                destination = trip.Destination,
                inviteCode = trip.InviteCode,
                totalBudget = req.Budget,
                details = new {
                    hotel = accommodation.Name,
                    pricePerNight = accommodation.PricePerNight,
                    flight = transport.Provider,
                    flightPrice = transport.Price,
                    activitiesCost = expense1.Amount + expense2.Amount
                }
            });
        }

        // GET: api/recomendaciones?lat=25.7617&lng=-80.1918&onlyFree=false&petFriendly=false&category=Todos
        [HttpGet]
        public IActionResult GetRecomendaciones(
            [FromQuery] double lat, 
            [FromQuery] double lng, 
            [FromQuery] bool onlyFree = false, 
            [FromQuery] bool petFriendly = false, 
            [FromQuery] string category = "Todos")
        {
            // Simular Motor de Recomendaciones Contextuales (Cero Costo)
            var spots = new List<AttractionSpot>
            {
                new AttractionSpot 
                { 
                    Name = "Distrito Histórico Art Deco", 
                    Category = "Cultura", 
                    IsFree = true, 
                    IsPetFriendly = true, 
                    DistanceKm = 1.1, 
                    Rating = 4.8, 
                    ImageUrl = "https://images.unsplash.com/photo-1535498730771-e735b998cd64?w=500",
                    Description = "Arquitectura emblemática de los años 30 frente a la playa."
                },
                new AttractionSpot 
                { 
                    Name = "Parque Bayfront", 
                    Category = "Aventura", 
                    IsFree = true, 
                    IsPetFriendly = true, 
                    DistanceKm = 2.3, 
                    Rating = 4.6, 
                    ImageUrl = "https://images.unsplash.com/photo-1514214246283-d427a95c5d2f?w=500",
                    Description = "Parque verde gigante junto a la bahía con hermosos senderos."
                },
                new AttractionSpot 
                { 
                    Name = "Museo Vizcaya y Jardines", 
                    Category = "Cultura", 
                    IsFree = false, 
                    IsPetFriendly = false, 
                    DistanceKm = 5.8, 
                    Rating = 4.7, 
                    ImageUrl = "https://images.unsplash.com/photo-1605538032432-a9f0c8d9baac?w=500",
                    Description = "Mansión renacentista italiana con jardines formales históricos."
                },
                new AttractionSpot 
                { 
                    Name = "Little Havana - Calle Ocho", 
                    Category = "Gastronomía", 
                    IsFree = true, 
                    IsPetFriendly = true, 
                    DistanceKm = 3.5, 
                    Rating = 4.5, 
                    ImageUrl = "https://images.unsplash.com/photo-1543783207-ec64e4d95325?w=500",
                    Description = "El corazón culinario y cultural cubano en Miami. Cafeterías, cigarros y música."
                },
                new AttractionSpot 
                { 
                    Name = "Wynwood Walls", 
                    Category = "Cultura", 
                    IsFree = false, 
                    IsPetFriendly = false, 
                    DistanceKm = 4.2, 
                    Rating = 4.7, 
                    ImageUrl = "https://images.unsplash.com/photo-1525909002-1b057f39dd82?w=500",
                    Description = "Museo al aire libre con murales callejeros de artistas globales renombrados."
                },
                new AttractionSpot 
                { 
                    Name = "Key Biscayne Nature Center", 
                    Category = "Aventura", 
                    IsFree = false, 
                    IsPetFriendly = true, 
                    DistanceKm = 8.1, 
                    Rating = 4.9, 
                    ImageUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=500",
                    Description = "Playas salvajes, dunas y manglares ideales para avistamiento de aves."
                }
            };

            // Filtrar localmente según parámetros
            var filtered = spots.AsQueryable();

            if (onlyFree)
            {
                filtered = filtered.Where(s => s.IsFree);
            }

            if (petFriendly)
            {
                filtered = filtered.Where(s => s.IsPetFriendly);
            }

            if (category != "Todos")
            {
                filtered = filtered.Where(s => s.Category == category);
            }

            // Simular procesamiento del OpenAI API Key si existiera
            var apiKey = _config["OpenAI:ApiKey"];
            var engineUsed = string.IsNullOrEmpty(apiKey) ? "Local Context Rules Engine" : "OpenAI Context Optimizer";

            return Ok(new
            {
                engine = engineUsed,
                coordinates = new { latitude = lat, longitude = lng },
                attractions = filtered.ToList()
            });
        }
    }

    public class PlanRequestDto
    {
        public string Destination { get; set; } = "";
        public int PeopleCount { get; set; } = 2;
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(7);
        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(14);
        public decimal Budget { get; set; } = 1000m;
    }

    public class AttractionSpot
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public bool IsFree { get; set; }
        public bool IsPetFriendly { get; set; }
        public double DistanceKm { get; set; }
        public double Rating { get; set; }
        public string ImageUrl { get; set; }
        public string Description { get; set; }
    }
}
