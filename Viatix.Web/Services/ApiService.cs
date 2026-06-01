using System.Net.Http;
using System.Net.Http.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
// Si tus entidades están en Viatix.Core, no necesitas importarlas aquí porque
// este servicio usa genéricos <T>, lo que lo hace súper reutilizable.

namespace Viatix.Web.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;

        // Constructor que inyecta el HttpClient configurado
        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // GET: Obtener lista completa (El que ya tenían)
        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            var response = await _httpClient.GetFromJsonAsync<List<T>>(endpoint);
            return response ?? new List<T>();
        }

        // GET: Obtener un solo elemento por su ID (Nuevo)
        public async Task<T> GetByIdAsync<T>(string endpoint, int id)
        {
            return await _httpClient.GetFromJsonAsync<T>($"{endpoint}/{id}");
        }

        // POST: Enviar un nuevo elemento para crearlo en la Base de Datos (Nuevo)
        public async Task<bool> CreateAsync<T>(string endpoint, T entity)
        {
            var response = await _httpClient.PostAsJsonAsync(endpoint, entity);
            return response.IsSuccessStatusCode; // Retorna true si se guardó bien
        }

        // PUT: Enviar un elemento modificado para actualizarlo (Nuevo)
        public async Task<bool> UpdateAsync<T>(string endpoint, int id, T entity)
        {
            var response = await _httpClient.PutAsJsonAsync($"{endpoint}/{id}", entity);
            return response.IsSuccessStatusCode;
        }

        // DELETE: Mandar la orden de eliminar un elemento por su ID (Nuevo)
        public async Task<bool> DeleteAsync(string endpoint, int id)
        {
            var response = await _httpClient.DeleteAsync($"{endpoint}/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}