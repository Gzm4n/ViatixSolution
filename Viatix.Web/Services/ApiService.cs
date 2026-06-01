using System.Net.Http.Json;
using Viatix.Core.Entities;

namespace Viatix.Web.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;

        // El constructor recibe el HttpClient que configuraremos en Program.cs
        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // Este método genérico trae una lista de cualquier tipo (ej. Accommodation)
        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            // Hace la petición GET a la API
            var response = await _httpClient.GetFromJsonAsync<List<T>>(endpoint);
            return response ?? new List<T>();
        }
    }
}