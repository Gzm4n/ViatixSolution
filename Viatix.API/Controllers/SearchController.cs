using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AllowAnonymous] // Permitir exploración libre y anónima antes de guardar
    public class SearchController : ControllerBase
    {
        // GET: api/search/lodging?query=Miami
        [HttpGet("lodging")]
        public async Task<IActionResult> SearchLodging([FromQuery] string query)
        {
            if (string.IsNullOrEmpty(query)) return BadRequest("El destino es requerido.");

            var (lat, lng) = await GeocodeCityAsync(query);

            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                client.DefaultRequestHeaders.Add("User-Agent", "ViatixTravelApp/1.0");

                // Consulta Overpass para alojamientos en un radio de 8km
                var overpassUrl = $"https://overpass-api.de/api/interpreter?data=[out:json];node(around:8000,{lat.ToString(System.Globalization.CultureInfo.InvariantCulture)},{lng.ToString(System.Globalization.CultureInfo.InvariantCulture)})[tourism~\"hotel|hostel|motel|guest_house\"];out 15;";
                var response = await client.GetFromJsonAsync<OverpassResponse>(overpassUrl);

                var results = new List<SearchResultItem>();
                if (response?.elements != null)
                {
                    var rng = new Random();
                    foreach (var element in response.elements)
                    {
                        var name = element.tags?.name ?? "Alojamiento Tradicional";
                        var type = element.tags?.tourism ?? "hotel";
                        var stars = rng.Next(3, 6);
                        var price = rng.Next(45, 280);

                        results.Add(new SearchResultItem
                        {
                            Name = name,
                            Location = $"{query} ({type})",
                            Price = price,
                            Rating = stars + Math.Round(rng.NextDouble() * 0.9, 1),
                            ImageUrl = GetHotelPlaceholderImage(name),
                            DeepLinkUrl = $"https://www.booking.com/searchresults.html?ss={Uri.EscapeDataString(name)}+{Uri.EscapeDataString(query)}",
                            Category = "Lodging",
                            Description = $"Hermoso {type} convenientemente ubicado. Incluye WiFi, aire acondicionado y servicios de primera."
                        });
                    }
                }

                // Fallback si Overpass no retorna nada
                if (!results.Any())
                {
                    results.AddRange(GetMockLodgings(query));
                }

                return Ok(results);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error Overpass: {ex.Message}");
                return Ok(GetMockLodgings(query));
            }
        }

        // GET: api/search/transport?from=Quito&to=Miami&date=2026-07-02
        [HttpGet("transport")]
        public IActionResult SearchTransport([FromQuery] string from, [FromQuery] string to, [FromQuery] string date)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to)) 
                return BadRequest("El origen y el destino son requeridos.");

            var rng = new Random();
            var searchDate = DateTime.TryParse(date, out var parsedDate) ? parsedDate : DateTime.Today.AddDays(14);

            // Generar vuelos y transportes simulados de alta fidelidad
            var airlines = new[] { "American Airlines", "LATAM Airlines", "Avianca", "Copa Airlines", "Delta Air Lines" };
            var results = new List<SearchResultItem>();

            for (int i = 0; i < 4; i++)
            {
                var provider = airlines[i % airlines.Length];
                var flightNum = rng.Next(100, 9999);
                var price = rng.Next(150, 480);
                var hour = rng.Next(6, 22);

                results.Add(new SearchResultItem
                {
                    Name = $"Vuelo {provider} #{flightNum}",
                    Location = $"{from} ✈️ {to}",
                    Price = price,
                    Rating = 4.0 + Math.Round(rng.NextDouble() * 0.9, 1),
                    ImageUrl = "https://images.unsplash.com/photo-1436491865332-7a61a109cc05?w=500",
                    DeepLinkUrl = $"https://www.google.com/search?q=vuelos+de+{Uri.EscapeDataString(from)}+a+{Uri.EscapeDataString(to)}+el+{searchDate:yyyy-MM-dd}",
                    Category = "Transport",
                    Description = $"Salida a las {hour:D2}:00. Equipaje de mano incluido. Vuelo operado por {provider}."
                });
            }

            return Ok(results);
        }

        // GET: api/search/leisure?query=Miami
        [HttpGet("leisure")]
        public async Task<IActionResult> SearchLeisure([FromQuery] string query)
        {
            if (string.IsNullOrEmpty(query)) return BadRequest("El destino es requerido.");

            var (lat, lng) = await GeocodeCityAsync(query);

            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                client.DefaultRequestHeaders.Add("User-Agent", "ViatixTravelApp/1.0");

                // Consulta Overpass para museos, atracciones, parques temáticos y miradores
                var overpassUrl = $"https://overpass-api.de/api/interpreter?data=[out:json];node(around:8000,{lat.ToString(System.Globalization.CultureInfo.InvariantCulture)},{lng.ToString(System.Globalization.CultureInfo.InvariantCulture)})[tourism~\"museum|viewpoint|theme_park|attraction|aquarium\"];out 15;";
                var response = await client.GetFromJsonAsync<OverpassResponse>(overpassUrl);

                var results = new List<SearchResultItem>();
                if (response?.elements != null)
                {
                    var rng = new Random();
                    foreach (var element in response.elements)
                    {
                        var name = element.tags?.name;
                        if (string.IsNullOrEmpty(name)) continue;
                        
                        var type = element.tags?.tourism ?? "Atracción";
                        var isFree = rng.Next(0, 2) == 0;
                        var price = isFree ? 0 : rng.Next(15, 60);

                        results.Add(new SearchResultItem
                        {
                            Name = name,
                            Location = $"{query} ({type})",
                            Price = price,
                            Rating = 4.2 + Math.Round(rng.NextDouble() * 0.7, 1),
                            ImageUrl = GetLeisurePlaceholderImage(name),
                            DeepLinkUrl = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(name)}+{Uri.EscapeDataString(query)}",
                            Category = "Leisure",
                            Description = $"Punto de interés turístico popular ({type}). Un lugar ideal para visitar en grupo."
                        });
                    }
                }

                if (!results.Any())
                {
                    results.AddRange(GetMockLeisures(query));
                }

                return Ok(results);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error Overpass Leisure: {ex.Message}");
                return Ok(GetMockLeisures(query));
            }
        }

        #region Helpers
        private async Task<(double Lat, double Lng)> GeocodeCityAsync(string city)
        {
            var normalized = city.ToLowerInvariant().Trim();
            if (normalized.Contains("miami")) return (25.7617, -80.1918);
            if (normalized.Contains("quito")) return (-0.1807, -78.4678);
            if (normalized.Contains("new york") || normalized.Contains("nueva york")) return (40.7128, -74.0060);
            if (normalized.Contains("paris") || normalized.Contains("parís")) return (48.8566, 2.3522);

            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                client.DefaultRequestHeaders.Add("User-Agent", "ViatixTravelApp/1.0");
                var response = await client.GetFromJsonAsync<List<NominatimResult>>($"https://nominatim.openstreetmap.org/search?q={Uri.EscapeDataString(city)}&format=json&limit=1");
                if (response != null && response.Any())
                {
                    var first = response.First();
                    if (double.TryParse(first.lat, System.Globalization.CultureInfo.InvariantCulture, out double lat) &&
                        double.TryParse(first.lon, System.Globalization.CultureInfo.InvariantCulture, out double lon))
                    {
                        return (lat, lon);
                    }
                }
            }
            catch { }
            return (25.7617, -80.1918);
        }

        private string GetHotelPlaceholderImage(string name)
        {
            var seed = Math.Abs(name.GetHashCode() % 100);
            if (seed % 3 == 0) return "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500";
            if (seed % 3 == 1) return "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500";
            return "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500";
        }

        private string GetLeisurePlaceholderImage(string name)
        {
            var seed = Math.Abs(name.GetHashCode() % 100);
            if (seed % 3 == 0) return "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=500";
            if (seed % 3 == 1) return "https://images.unsplash.com/photo-1582719508461-905c673771fd?w=500";
            return "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500";
        }

        private List<SearchResultItem> GetMockLodgings(string city)
        {
            var normalized = city.ToLowerInvariant().Trim();
            if (normalized.Contains("paris") || normalized.Contains("parís"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Hôtel Ritz Paris", Location = "Place Vendôme, Paris", Price = 980, Rating = 4.9, ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500", DeepLinkUrl = "https://www.booking.com/hotel/fr/ritz-paris.html", Category = "Lodging", Description = "Lujo legendario en el corazón histórico de París." },
                    new SearchResultItem { Name = "Generator Paris", Location = "Place du Colonel Fabien, Paris", Price = 42, Rating = 4.3, ImageUrl = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500", DeepLinkUrl = "https://www.booking.com/hotel/fr/generator-paris.html", Category = "Lodging", Description = "Hostal de diseño con terraza en la azotea y lounge de moda." },
                    new SearchResultItem { Name = "Pullman Paris Tour Eiffel", Location = "Avenue de Suffren, Paris", Price = 320, Rating = 4.7, ImageUrl = "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500", DeepLinkUrl = "https://www.booking.com/hotel/fr/pullman-paris-tour-eiffel.html", Category = "Lodging", Description = "Habitaciones modernas con balcones y vistas espectaculares a la Torre Eiffel." }
                };
            }
            if (normalized.Contains("miami"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "The Setai Miami Beach", Location = "Collins Ave, Miami Beach", Price = 750, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500", DeepLinkUrl = "https://www.booking.com/hotel/us/the-setai.html", Category = "Lodging", Description = "Oasis asiático sereno frente al mar con servicio de 5 estrellas." },
                    new SearchResultItem { Name = "Miami Beach Hostel", Location = "South Beach, Miami", Price = 38, Rating = 4.1, ImageUrl = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Ambiente jovial y piscina al aire libre a pasos de Ocean Drive." },
                    new SearchResultItem { Name = "Fontainebleau Miami Beach", Location = "Collins Ave, Miami Beach", Price = 290, Rating = 4.6, ImageUrl = "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500", DeepLinkUrl = "https://www.booking.com/hotel/us/fontainebleau-resort-spa.html", Category = "Lodging", Description = "Emblemático resort con discoteca exclusiva, restaurantes Michelin y megapiscina." }
                };
            }
            if (normalized.Contains("new york") || normalized.Contains("nueva york"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "The Plaza Hotel", Location = "Fifth Avenue, New York", Price = 850, Rating = 4.9, ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "El hotel más famoso del mundo, junto a Central Park." },
                    new SearchResultItem { Name = "Arlo NoMad", Location = "31st Street, Midtown NY", Price = 180, Rating = 4.5, ImageUrl = "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Diseño urbano minimalista con impresionantes vistas al Empire State." }
                };
            }
            if (normalized.Contains("quito"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Casa Gangotena Hotel", Location = "Plaza San Francisco, Quito", Price = 380, Rating = 4.9, ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Casona histórica renacentista en el corazón del centro colonial." },
                    new SearchResultItem { Name = "Swissôtel Quito", Location = "Av. 12 de Octubre, Quito", Price = 110, Rating = 4.7, ImageUrl = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Lujo suizo con uno de los mejores centros de spa de la ciudad." }
                };
            }
            if (normalized.Contains("tokyo") || normalized.Contains("tokio"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Park Hyatt Tokyo", Location = "Nishi-Shinjuku, Tokyo", Price = 720, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "El icónico hotel de la película Lost in Translation." },
                    new SearchResultItem { Name = "Nine Hours Capsule Hotel", Location = "Shinjuku, Tokyo", Price = 45, Rating = 4.4, ImageUrl = "https://images.unsplash.com/photo-1540555700478-4be289fbecef?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Experiencia futurista japonesa de cápsula inteligente ultralimpia." }
                };
            }

            return new List<SearchResultItem>
            {
                new SearchResultItem { Name = $"Grand Plaza Hotel {city}", Location = $"{city} Center", Price = 120, Rating = 4.6, ImageUrl = "https://images.unsplash.com/photo-1566073771259-6a8506099945?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Alojamiento confortable con excelente ubicación céntrica y piscina." },
                new SearchResultItem { Name = $"Sunset Resort {city}", Location = $"{city} Beach/View", Price = 165, Rating = 4.5, ImageUrl = "https://images.unsplash.com/photo-1520250497591-112f2f40a3f4?w=500", DeepLinkUrl = "https://www.booking.com", Category = "Lodging", Description = "Hermosas vistas panorámicas y desayuno buffet premium." }
            };
        }

        private List<SearchResultItem> GetMockLeisures(string city)
        {
            var normalized = city.ToLowerInvariant().Trim();
            if (normalized.Contains("paris") || normalized.Contains("parís"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Torre Eiffel y Campos de Marte", Location = "Champ de Mars, Paris", Price = 25, Rating = 4.9, ImageUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=500", DeepLinkUrl = "https://www.google.com/maps/place/Eiffel+Tower", Category = "Leisure", Description = "El monumento más visitado del mundo. Impresionante subida con vistas panorámicas." },
                    new SearchResultItem { Name = "Museo del Louvre", Location = "Rue de Rivoli, Paris", Price = 17, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1582719508461-905c673771fd?w=500", DeepLinkUrl = "https://www.google.com/maps/place/Louvre+Museum", Category = "Leisure", Description = "Hogar de la Mona Lisa y miles de tesoros artísticos históricos." },
                    new SearchResultItem { Name = "Catedral de Notre-Dame", Location = "Île de la Cité, Paris", Price = 0, Rating = 4.7, ImageUrl = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "Obra maestra de la arquitectura gótica francesa frente al Sena." }
                };
            }
            if (normalized.Contains("miami"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Wynwood Walls Street Art", Location = "Wynwood, Miami", Price = 12, Rating = 4.7, ImageUrl = "https://images.unsplash.com/photo-1582719508461-905c673771fd?w=500", DeepLinkUrl = "https://www.google.com/maps/place/Wynwood+Walls", Category = "Leisure", Description = "Museo de arte callejero al aire libre con murales gigantes de grafiteros célebres." },
                    new SearchResultItem { Name = "Vizcaya Museum & Gardens", Location = "Coconut Grove, Miami", Price = 25, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "Mansión renacentista italiana con suntuosos jardines de fantasía frente a la bahía." }
                };
            }
            if (normalized.Contains("quito"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "El Panecillo y Centro Histórico", Location = "Centro de Quito", Price = 0, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "Mirador natural de la Virgen de Legarda sobre el centro colonial mejor preservado." },
                    new SearchResultItem { Name = "Ciudad Mitad del Mundo", Location = "San Antonio de Pichincha", Price = 5, Rating = 4.6, ImageUrl = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "Párate en la línea ecuatorial que divide el hemisferio Norte del hemisferio Sur." }
                };
            }
            if (normalized.Contains("new york") || normalized.Contains("nueva york"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Central Park", Location = "Manhattan, NY", Price = 0, Rating = 4.9, ImageUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "El pulmón verde de Manhattan. Ideal para caminar, ir en bote o picnic." },
                    new SearchResultItem { Name = "Estatua de la Libertad", Location = "Liberty Island, NY", Price = 24, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "El gran símbolo de la libertad de Estados Unidos." }
                };
            }
            if (normalized.Contains("tokyo") || normalized.Contains("tokio"))
            {
                return new List<SearchResultItem>
                {
                    new SearchResultItem { Name = "Templo Senso-ji Asakusa", Location = "Asakusa, Tokyo", Price = 0, Rating = 4.9, ImageUrl = "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "El templo budista más antiguo y colorido de Tokio." },
                    new SearchResultItem { Name = "Cruce de Shibuya y Hachiko", Location = "Shibuya, Tokyo", Price = 0, Rating = 4.8, ImageUrl = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "El cruce peatonal más transitado del mundo." }
                };
            }

            return new List<SearchResultItem>
            {
                new SearchResultItem { Name = $"Atracción Turística Central de {city}", Location = city, Price = 10, Rating = 4.5, ImageUrl = "https://images.unsplash.com/photo-1582719508461-905c673771fd?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "Gran punto de interés cultural histórico." },
                new SearchResultItem { Name = $"Parque Recreacional de {city}", Location = city, Price = 0, Rating = 4.4, ImageUrl = "https://images.unsplash.com/photo-1469854523086-cc02fe5d8800?w=500", DeepLinkUrl = "https://www.google.com/maps", Category = "Leisure", Description = "Senderos naturales ideales para recrearse gratis." }
            };
        }
        #endregion
    }

    public class NominatimResult
    {
        public string lat { get; set; }
        public string lon { get; set; }
    }

    public class OverpassResponse
    {
        public List<OverpassElement> elements { get; set; }
    }

    public class OverpassElement
    {
        public long id { get; set; }
        public double lat { get; set; }
        public double lon { get; set; }
        public OverpassTags tags { get; set; }
    }

    public class OverpassTags
    {
        public string name { get; set; }
        public string tourism { get; set; }
    }

    public class SearchResultItem
    {
        public string Name { get; set; }
        public string Location { get; set; }
        public decimal Price { get; set; }
        public double Rating { get; set; }
        public string ImageUrl { get; set; }
        public string DeepLinkUrl { get; set; }
        public string Category { get; set; } // "Lodging", "Transport", "Leisure"
        public string Description { get; set; }
    }
}
