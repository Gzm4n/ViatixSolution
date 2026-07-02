using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using Viatix.Core.Entities;

namespace Viatix.Mobile.Services
{
    public class MobileApiService
    {
        private readonly HttpClient _httpClient;
        private HubConnection? _hubConnection;
        private string? _authToken;

        public static string BaseUrl => 
            DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5272/" : "http://localhost:5272/";

        public string? AuthToken => _authToken;
        public string? LoggedInUserName { get; private set; }
        public int LoggedInUserId { get; private set; }

        public event Action<string>? OnNotificationReceived;

        public MobileApiService()
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl + "api/")
            };
        }

        // Login
        public async Task<bool> LoginAsync(string email, string password)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("auth/login", new { Email = email, Password = password });
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                    if (result != null && !string.IsNullOrEmpty(result.Token))
                    {
                        _authToken = result.Token;
                        LoggedInUserName = result.User?.Name;
                        LoggedInUserId = result.User?.Id ?? 0;
                        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _authToken);
                        
                        // Inicializar SignalR después del login
                        await StartSignalRAsync();
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error de Login: {ex.Message}");
            }
            return false;
        }

        // Register
        public async Task<bool> RegisterAsync(string name, string email, string password)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("auth/register", new { Name = name, Email = email, Password = password });
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error de Registro: {ex.Message}");
                return false;
            }
        }

        // GET genérico
        public async Task<List<T>> GetListAsync<T>(string endpoint)
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<List<T>>(endpoint);
                return response ?? new List<T>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error GET {endpoint}: {ex.Message}");
                return new List<T>();
            }
        }

        // POST genérico
        public async Task<bool> CreateAsync<T>(string endpoint, T entity)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync(endpoint, entity);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error POST {endpoint}: {ex.Message}");
                return false;
            }
        }

        // DELETE genérico
        public async Task<bool> DeleteAsync(string endpoint, int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"{endpoint}/{id}");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error DELETE {endpoint}/{id}: {ex.Message}");
                return false;
            }
        }

        // Inicializar SignalR para recibir notificaciones en tiempo real
        private async Task StartSignalRAsync()
        {
            try
            {
                _hubConnection = new HubConnectionBuilder()
                    .WithUrl(BaseUrl + "notificationHub")
                    .WithAutomaticReconnect()
                    .Build();

                _hubConnection.On<string>("ReceiveNotification", (message) =>
                {
                    OnNotificationReceived?.Invoke(message);
                });

                await _hubConnection.StartAsync();

                // Unirse al grupo del viaje por defecto (Viaje 1 sembrado)
                await _hubConnection.InvokeAsync("JoinTrip", 1);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al iniciar SignalR: {ex.Message}");
            }
        }

        // Cerrar sesión
        public async Task LogoutAsync()
        {
            if (_hubConnection != null)
            {
                await _hubConnection.InvokeAsync("LeaveTrip", 1);
                await _hubConnection.StopAsync();
                await _hubConnection.DisposeAsync();
                _hubConnection = null;
            }
            _authToken = null;
            LoggedInUserName = null;
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        // Obtener balance de deudas optimizado (Splitwise) para móvil
        public async Task<MobileExpenseSettlementDto> GetSettlementAsync(int tripId)
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<MobileExpenseSettlementDto>($"expenses/trip/{tripId}/settlement");
                return response ?? new MobileExpenseSettlementDto();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error GetSettlementAsync: {ex.Message}");
                return new MobileExpenseSettlementDto();
            }
        }

        private class LoginResponse
        {
            public string? Token { get; set; }
            public UserResponse? User { get; set; }
        }

        private class UserResponse
        {
            public int Id { get; set; }
            public string? Name { get; set; }
            public string? Email { get; set; }
        }
    }

    public class MobileExpenseSettlementDto
    {
        public decimal TotalAmount { get; set; }
        public decimal SharePerPerson { get; set; }
        public List<MobileUserBalanceDto> Balances { get; set; } = new List<MobileUserBalanceDto>();
        public List<MobileDebtTransferDto> Transfers { get; set; } = new List<MobileDebtTransferDto>();
    }

    public class MobileUserBalanceDto
    {
        public string Name { get; set; }
        public decimal Paid { get; set; }
        public decimal Net { get; set; }
    }

    public class MobileDebtTransferDto
    {
        public string From { get; set; }
        public string To { get; set; }
        public decimal Amount { get; set; }
    }
}
