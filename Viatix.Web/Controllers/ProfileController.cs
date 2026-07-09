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
    public class ProfileController : Controller
    {
        private readonly HttpClient _httpClient;

        public ProfileController()
        {
            _httpClient = new HttpClient();
            _httpClient.BaseAddress = new Uri("http://localhost:5272/api/");
        }

        // GET: Profile
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var userName = HttpContext.Session.GetString("UserName");
            var userEmail = HttpContext.Session.GetString("UserEmail");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            // Cargar todos los viajes
            List<Trip> trips = new List<Trip>();
            try
            {
                trips = await _httpClient.GetFromJsonAsync<List<Trip>>("trips") ?? new List<Trip>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Profile error loading trips: {ex.Message}");
            }

            // Cargar todos los gastos para calcular estadísticas acumuladas
            decimal totalSpent = 0;
            int expenseCount = 0;
            try
            {
                var expenses = await _httpClient.GetFromJsonAsync<List<Expense>>("expenses") ?? new List<Expense>();
                // Filtrar gastos pagados por el usuario
                var userExpenses = expenses.Where(e => e.PaidBy == userName).ToList();
                totalSpent = userExpenses.Sum(e => e.Amount);
                expenseCount = userExpenses.Count;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Profile error loading expenses: {ex.Message}");
            }

            ViewBag.UserName = userName;
            ViewBag.UserEmail = userEmail;
            ViewBag.UserRole = userRole;
            ViewBag.TripCount = trips.Count;
            ViewBag.TotalSpent = totalSpent;
            ViewBag.ExpenseCount = expenseCount;

            return View();
        }
    }
}
