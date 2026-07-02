using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous] // Permitir acceso libre para demostración local sin trabas
    public class RecomendacionesController : ControllerBase
    {
        private readonly IConfiguration _config;

        public RecomendacionesController(IConfiguration config)
        {
            _config = config;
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
