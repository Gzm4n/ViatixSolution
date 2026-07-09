using System.Net.Http;
using System.Net.Http.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Viatix.Web.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Constructor que inyecta HttpClient e HttpContextAccessor
        public ApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
        }

        // Agrega el Token JWT de la sesión a las cabeceras HTTP
        private void AddAuthHeader()
        {
            var token = _httpContextAccessor.HttpContext?.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        // GET: Obtener lista completa (El que ya tenían)
        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            AddAuthHeader();
            try
            {
                var response = await _httpClient.GetFromJsonAsync<List<T>>(endpoint);
                return response ?? new List<T>();
            }
            catch
            {
                return new List<T>();
            }
        }

        // GET: Obtener un solo elemento por su ID (Nuevo)
        public async Task<T> GetByIdAsync<T>(string endpoint, int id)
        {
            AddAuthHeader();
            return await _httpClient.GetFromJsonAsync<T>($"{endpoint}/{id}");
        }

        // POST: Enviar un nuevo elemento para crearlo en la Base de Datos (Nuevo)
        public async Task<bool> CreateAsync<T>(string endpoint, T entity)
        {
            AddAuthHeader();
            var response = await _httpClient.PostAsJsonAsync(endpoint, entity);
            return response.IsSuccessStatusCode; // Retorna true si se guardó bien
        }

        // PUT: Enviar un elemento modificado para actualizarlo (Nuevo)
        public async Task<bool> UpdateAsync<T>(string endpoint, int id, T entity)
        {
            AddAuthHeader();
            var response = await _httpClient.PutAsJsonAsync($"{endpoint}/{id}", entity);
            return response.IsSuccessStatusCode;
        }

        // DELETE: Mandar la orden de eliminar un elemento por su ID (Nuevo)
        public async Task<bool> DeleteAsync(string endpoint, int id)
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync($"{endpoint}/{id}");
            return response.IsSuccessStatusCode;
        }

        // GET: Obtener balance de deudas optimizado (Splitwise)
        public async Task<ExpenseSettlementDto> GetSettlementAsync(int tripId)
        {
            AddAuthHeader();
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ExpenseSettlementDto>($"expenses/trip/{tripId}/settlement");
                return response ?? new ExpenseSettlementDto();
            }
            catch
            {
                return new ExpenseSettlementDto();
            }
        }

        // GET: Llamada genérica de búsqueda con JWT adjunto
        public async Task<List<T>> GetSearchListAsync<T>(string endpoint)
        {
            AddAuthHeader();
            try
            {
                var response = await _httpClient.GetFromJsonAsync<List<T>>(endpoint);
                return response ?? new List<T>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Search Api Error: {ex.Message}");
                return new List<T>();
            }
        }
    }

    public class ExpenseSettlementDto
    {
        public decimal TotalAmount { get; set; }
        public decimal SharePerPerson { get; set; }
        public List<UserBalanceDto> Balances { get; set; } = new List<UserBalanceDto>();
        public List<DebtTransferDto> Transfers { get; set; } = new List<DebtTransferDto>();
    }

    public class UserBalanceDto
    {
        public string Name { get; set; }
        public decimal Paid { get; set; }
        public decimal Net { get; set; }
    }

    public class DebtTransferDto
    {
        public string From { get; set; }
        public string To { get; set; }
        public decimal Amount { get; set; }
    }
}