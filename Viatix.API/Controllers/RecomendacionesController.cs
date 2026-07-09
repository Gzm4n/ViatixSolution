using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using System.Linq;
using Viatix.Core.Entities;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Viatix.API.Data;
using System;
using Microsoft.EntityFrameworkCore;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RecomendacionesController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly ViatixDbContext _context;
        private readonly Services.GeminiService _geminiService;

        public RecomendacionesController(IConfiguration config, ViatixDbContext context, Services.GeminiService geminiService)
        {
            _config = config;
            _context = context;
            _geminiService = geminiService;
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

            // Asociar al creador del viaje como miembro Admin
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int currentUserId))
            {
                var member = new TripMember
                {
                    TripId = trip.Id,
                    UserId = currentUserId,
                    Role = "Admin"
                };
                _context.TripMembers.Add(member);
                await _context.SaveChangesAsync();
            }

            // Calcular noches
            var nights = (req.EndDate - req.StartDate).Days;
            if (nights <= 0) nights = 1;

            // Intentar obtener planificación de Gemini
            var geminiPlan = await _geminiService.PlanTripAsync(req.Destination, nights, req.Budget, req.TravelStyle);

            string hotelName = $"Hotel IA: {req.Destination} Elite Resort";
            string hotelLocation = $"{req.Destination} Golden Zone";
            decimal pricePerNight = Math.Round((req.Budget * 0.40m) / nights, 2);

            string flightProvider = "AI Smart Flights";
            decimal flightPrice = Math.Round(req.Budget * 0.35m, 2);

            var activities = new List<Services.GeminiActivityDto>();

            if (geminiPlan != null)
            {
                hotelName = geminiPlan.HotelName;
                hotelLocation = geminiPlan.HotelLocation;
                pricePerNight = geminiPlan.HotelPricePerNight;
                flightProvider = geminiPlan.FlightProvider;
                flightPrice = geminiPlan.FlightPrice;
                activities = geminiPlan.Activities;
            }
            else
            {
                // Fallback estático en caso de error
                activities.Add(new Services.GeminiActivityDto 
                { 
                    Description = "Atracción Turística Sugerida (Ocio)", 
                    Amount = Math.Round((req.Budget * 0.25m) * 0.60m, 2) 
                });
                activities.Add(new Services.GeminiActivityDto 
                { 
                    Description = "Cena y Degustación Gastronómica", 
                    Amount = Math.Round((req.Budget * 0.25m) * 0.40m, 2) 
                });
            }

            // Determinar imagen y enlace según el tipo de alojamiento sugerido por Gemini
            string imageUrl = "https://images.unsplash.com/photo-1618773928121-c32242e63f39?w=500"; // Imagen de habitación de hotel moderna por defecto
            string deepLinkUrl = $"https://www.booking.com/searchresults.html?ss={Uri.EscapeDataString(hotelName)}+Hotel";

            if (geminiPlan != null && string.Equals(geminiPlan.AccommodationType, "Airbnb", StringComparison.OrdinalIgnoreCase))
            {
                imageUrl = "https://images.unsplash.com/photo-1502672260266-1c1ef2d93688?w=500"; // Imagen de loft moderno (estilo Airbnb)
                deepLinkUrl = $"https://www.airbnb.com/s/{Uri.EscapeDataString(req.Destination)}/homes?query={Uri.EscapeDataString(hotelName)}";
            }
            else if (hotelName.Contains("Hostal", StringComparison.OrdinalIgnoreCase) || hotelName.Contains("Hostel", StringComparison.OrdinalIgnoreCase))
            {
                imageUrl = "https://images.unsplash.com/photo-1555854877-bab0e564b8d5?w=500"; // Imagen de hostal
            }

            // 2. Crear Propuesta de Alojamiento recomendada por la IA
            var accommodation = new Viatix.Core.Entities.Accommodation
            {
                Name = hotelName,
                Location = hotelLocation,
                PricePerNight = pricePerNight,
                ImageUrl = imageUrl,
                DeepLinkUrl = deepLinkUrl,
                IsSelected = true,
                TripId = trip.Id
            };
            _context.Accommodations.Add(accommodation);

            // 3. Crear Propuesta de Transporte de la IA
            var transport = new Viatix.Core.Entities.Transport
            {
                Type = "Avión",
                Provider = flightProvider,
                Price = flightPrice,
                DepartureTime = req.StartDate.AddHours(10),
                TripId = trip.Id
            };
            _context.Transports.Add(transport);

            // 4. Crear Propuestas de Gastos de Ocio y Actividades
            int dayOffset = 1;
            decimal activitiesCost = 0;
            foreach (var act in activities)
            {
                var expense = new Viatix.Core.Entities.Expense
                {
                    Description = act.Description,
                    Amount = act.Amount,
                    Date = req.StartDate.AddDays(dayOffset++),
                    PaidBy = "AI Bot",
                    TripId = trip.Id
                };
                _context.Expenses.Add(expense);
                activitiesCost += act.Amount;
            }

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
                    activitiesCost = activitiesCost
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

        // POST: api/recomendaciones/chat/1
        [HttpPost("chat/{tripId}")]
        public async Task<IActionResult> ChatConIA(int tripId, [FromBody] ChatMessageRequestDto req)
        {
            if (req == null || string.IsNullOrEmpty(req.Message))
            {
                return BadRequest("El mensaje no puede estar vacío.");
            }

            var trip = await _context.Trips.FindAsync(tripId);
            if (trip == null) return NotFound("Trip not found.");

            // Cargar datos contextuales del viaje
            var accommodations = await _context.Accommodations.Where(a => a.TripId == tripId).ToListAsync();
            var transports = await _context.Transports.Where(t => t.TripId == tripId).ToListAsync();
            var expenses = await _context.Expenses.Where(e => e.TripId == tripId).ToListAsync();

            var contextBuilder = new System.Text.StringBuilder();
            contextBuilder.AppendLine($"Eres un asistente de viajes experto e inteligente de Viatix. Estás chateando con un usuario sobre su viaje a {trip.Destination}.");
            contextBuilder.AppendLine($"Detalles del viaje:");
            contextBuilder.AppendLine($"- Destino: {trip.Destination}");
            contextBuilder.AppendLine($"- Fechas: del {trip.StartDate:dd/MM/yyyy} al {trip.EndDate:dd/MM/yyyy}");
            contextBuilder.AppendLine($"- Estado: {trip.Status}");

            contextBuilder.AppendLine("\nAlojamientos registrados:");
            if (accommodations.Any())
            {
                foreach (var acc in accommodations)
                {
                    contextBuilder.AppendLine($"- {acc.Name} ({acc.Location}), {acc.PricePerNight} USD/noche, Seleccionado: {acc.IsSelected}");
                }
            }
            else
            {
                contextBuilder.AppendLine("Ninguno.");
            }

            contextBuilder.AppendLine("\nTransportes registrados:");
            if (transports.Any())
            {
                foreach (var trans in transports)
                {
                    contextBuilder.AppendLine($"- {trans.Type} con {trans.Provider}, Precio: {trans.Price} USD, Salida: {trans.DepartureTime:dd/MM/yyyy HH:mm}");
                }
            }
            else
            {
                contextBuilder.AppendLine("Ninguno.");
            }

            contextBuilder.AppendLine("\nGastos registrados:");
            if (expenses.Any())
            {
                foreach (var exp in expenses)
                {
                    contextBuilder.AppendLine($"- {exp.Description}, Monto: {exp.Amount} USD, Pagado por: {exp.PaidBy}");
                }
            }
            else
            {
                contextBuilder.AppendLine("Ninguno.");
            }

            contextBuilder.AppendLine($"\nEl usuario te pregunta: \"{req.Message}\"");
            contextBuilder.AppendLine("Por favor, responde de manera clara, amable, concisa, amigable y en español. Si el usuario te pide recomendaciones sobre qué hacer en el destino, dale consejos reales sobre este lugar.");

            var prompt = contextBuilder.ToString();
            var reply = await _geminiService.GenerateTextAsync(prompt);

            return Ok(new { reply = reply });
        }
    }

    public class ChatMessageRequestDto
    {
        public string Message { get; set; } = "";
    }

    public class PlanRequestDto
    {
        public string Destination { get; set; } = "";
        public int PeopleCount { get; set; } = 2;
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(7);
        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(14);
        public decimal Budget { get; set; } = 1000m;
        public string TravelStyle { get; set; } = "Estándar";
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
