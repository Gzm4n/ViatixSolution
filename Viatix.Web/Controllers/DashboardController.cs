using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Viatix.Core.Entities;

namespace Viatix.Web.Controllers
{
    public class DashboardController : Controller
    {
        private readonly HttpClient _httpClient;

        public DashboardController()
        {
            _httpClient = new HttpClient();
            _httpClient.BaseAddress = new Uri("http://localhost:5272/api/");
        }

        // GET: Dashboard
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            List<Trip> trips = new List<Trip>();
            List<Expense> expenses = new List<Expense>();

            try
            {
                trips = await _httpClient.GetFromJsonAsync<List<Trip>>("trips") ?? new List<Trip>();
                expenses = await _httpClient.GetFromJsonAsync<List<Expense>>("expenses") ?? new List<Expense>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Dashboard loading error: {ex.Message}");
            }

            // Categorizar la lista de gastos reales
            decimal totalLodgingSpent = 0;
            decimal totalTransportSpent = 0;
            decimal totalActivitiesSpent = 0;

            foreach (var exp in expenses)
            {
                var desc = exp.Description.ToLower();
                if (desc.Contains("hotel") || desc.Contains("alojamiento") || desc.Contains("loft") || desc.Contains("hostal") || desc.Contains("airbnb") || desc.Contains("hospedaje"))
                {
                    totalLodgingSpent += exp.Amount;
                }
                else if (desc.Contains("vuelo") || desc.Contains("avión") || desc.Contains("transporte") || desc.Contains("bus") || desc.Contains("tren") || desc.Contains("taxi") || desc.Contains("pasaje") || desc.Contains("carro") || desc.Contains("renta"))
                {
                    totalTransportSpent += exp.Amount;
                }
                else
                {
                    totalActivitiesSpent += exp.Amount;
                }
            }

            // Si no hay gastos reales, inyectamos montos demo para que el gráfico de dona (Chart.js) no esté vacío al presentarlo
            if (expenses.Count == 0 && trips.Count > 0)
            {
                totalLodgingSpent = 480.00m;
                totalTransportSpent = 350.00m;
                totalActivitiesSpent = 170.00m;
            }

            ViewBag.TripCount = trips.Count;
            ViewBag.TotalSpent = totalLodgingSpent + totalTransportSpent + totalActivitiesSpent;
            ViewBag.LodgingSpent = totalLodgingSpent;
            ViewBag.TransportSpent = totalTransportSpent;
            ViewBag.ActivitiesSpent = totalActivitiesSpent;

            return View();
        }
    }
}
