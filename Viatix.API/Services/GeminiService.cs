using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Viatix.API.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _model;
        private readonly ILogger<GeminiService> _logger;

        public GeminiService(HttpClient httpClient, IConfiguration configuration, ILogger<GeminiService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["Gemini:ApiKey"] ?? "";
            _model = configuration["Gemini:Model"] ?? "gemini-2.5-flash";
        }

        public async Task<GeminiPlanResult?> PlanTripAsync(string destination, int nights, decimal budget, string travelStyle = "Estándar")
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                _logger.LogWarning("Gemini API Key is not configured.");
                return null;
            }

            var prompt = $"Genera un plan de viaje con estilo '{travelStyle}' para {destination} por {nights} noches con un presupuesto total de {budget} USD. " +
                         $"Sugiéreme un alojamiento específico, real y acorde con el estilo '{travelStyle}' (puede ser un Hotel o un Airbnb) con su costo aproximado por noche. " +
                         $"Para el tipo de alojamiento, especifica si es 'Hotel' o 'Airbnb' en el campo accommodationType. " +
                         $"Sugiéreme también una aerolínea real y su costo estimado de vuelo, y dos actividades o atracciones de ocio típicas con sus precios estimados acordes al estilo '{travelStyle}'. " +
                         $"Ajusta todos los costos para que la suma total (alojamiento por {nights} noches + vuelo + actividades) se mantenga dentro del presupuesto de {budget} USD de manera realista.";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    responseSchema = new
                    {
                        type = "OBJECT",
                        properties = new
                        {
                            hotelName = new { type = "STRING" },
                            hotelLocation = new { type = "STRING" },
                            hotelPricePerNight = new { type = "NUMBER" },
                            accommodationType = new { type = "STRING" },
                            flightProvider = new { type = "STRING" },
                            flightPrice = new { type = "NUMBER" },
                            activities = new
                            {
                                type = "ARRAY",
                                items = new
                                {
                                    type = "OBJECT",
                                    properties = new
                                    {
                                        description = new { type = "STRING" },
                                        amount = new { type = "NUMBER" }
                                    },
                                    required = new[] { "description", "amount" }
                                }
                            }
                        },
                        required = new[] { "hotelName", "hotelLocation", "hotelPricePerNight", "accommodationType", "flightProvider", "flightPrice", "activities" }
                    }
                }
            };

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, requestBody);
                if (!response.IsSuccessStatusCode)
                {
                    var errorMsg = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Gemini API error. Status: {response.StatusCode}, Message: {errorMsg}");
                    return null;
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<GeminiApiResponse>();
                var jsonText = apiResponse?.Candidates?[0]?.Content?.Parts?[0]?.Text;

                if (string.IsNullOrEmpty(jsonText))
                {
                    _logger.LogError("Received empty response from Gemini API.");
                    return null;
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                return JsonSerializer.Deserialize<GeminiPlanResult>(jsonText, options);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini API");
                return null;
            }
        }

        public async Task<string> GenerateTextAsync(string prompt)
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                _logger.LogWarning("Gemini API Key is not configured for general generation.");
                return "La clave de la API de Gemini no está configurada.";
            }

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, requestBody);
                if (!response.IsSuccessStatusCode)
                {
                    var errorMsg = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Gemini API error during text generation: {errorMsg}");
                    return "Lo siento, hubo un problema al conectar con la IA de Gemini.";
                }

                var apiResponse = await response.Content.ReadFromJsonAsync<GeminiApiResponse>();
                var responseText = apiResponse?.Candidates?[0]?.Content?.Parts?[0]?.Text;
                return responseText ?? "No recibí respuesta de la IA.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Gemini API for text generation");
                return "Hubo un error interno al conectar con la IA.";
            }
        }
    }

    public class GeminiPlanResult
    {
        public string HotelName { get; set; } = "";
        public string HotelLocation { get; set; } = "";
        public decimal HotelPricePerNight { get; set; }
        public string AccommodationType { get; set; } = "Hotel"; // "Hotel" o "Airbnb"
        public string FlightProvider { get; set; } = "";
        public decimal FlightPrice { get; set; }
        public List<GeminiActivityDto> Activities { get; set; } = new();
    }

    public class GeminiActivityDto
    {
        public string Description { get; set; } = "";
        public decimal Amount { get; set; }
    }

    // DTOs para parsear la respuesta nativa de Gemini
    internal class GeminiApiResponse
    {
        [JsonPropertyName("candidates")]
        public List<GeminiCandidate>? Candidates { get; set; }
    }

    internal class GeminiCandidate
    {
        [JsonPropertyName("content")]
        public GeminiContent? Content { get; set; }
    }

    internal class GeminiContent
    {
        [JsonPropertyName("parts")]
        public List<GeminiPart>? Parts { get; set; }
    }

    internal class GeminiPart
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}
