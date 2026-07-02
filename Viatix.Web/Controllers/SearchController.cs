using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Viatix.Core.Entities;
using Viatix.Web.Services;

namespace Viatix.Web.Controllers
{
    public class SearchController : Controller
    {
        private readonly ApiService _apiService;

        public SearchController(ApiService apiService)
        {
            _apiService = apiService;
        }

        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (string.IsNullOrEmpty(token))
            {
                context.Result = RedirectToAction("Login", "Account");
            }
            base.OnActionExecuting(context);
        }

        // Redirigir siempre al detalle del viaje unificado
        public IActionResult Index(string destination, int? tripId)
        {
            if (tripId == null || tripId == 0)
            {
                return RedirectToAction("Index", "Trips");
            }
            return RedirectToAction("Details", "Trips", new { id = tripId, searchDest = destination });
        }

        // POST: Search/ImportLodging
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportLodging(string name, string location, decimal price, string imageUrl, string deepLink, int? tripId, string destination)
        {
            if (tripId == null || tripId == 0)
            {
                var trips = await _apiService.GetListAsync<Trip>("trips");
                tripId = trips.FirstOrDefault()?.Id ?? 1;
            }

            var accommodation = new Accommodation
            {
                Name = name,
                Location = location,
                PricePerNight = price,
                ImageUrl = imageUrl,
                DeepLinkUrl = deepLink,
                IsSelected = false,
                TripId = tripId.Value
            };

            var success = await _apiService.CreateAsync("accommodations", accommodation);
            if (success)
            {
                TempData["SuccessMessage"] = $"¡Alojamiento '{name}' importado con éxito!";
            }
            else
            {
                TempData["ErrorMessage"] = "No se pudo importar el alojamiento en el backend.";
            }

            return RedirectToAction("Details", "Trips", new { id = tripId, searchDest = destination });
        }

        // POST: Search/ImportTransport
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportTransport(string name, string location, decimal price, string provider, int? tripId, string destination)
        {
            if (tripId == null || tripId == 0)
            {
                var trips = await _apiService.GetListAsync<Trip>("trips");
                tripId = trips.FirstOrDefault()?.Id ?? 1;
            }

            var transport = new Transport
            {
                Type = name,
                Provider = provider,
                Price = price,
                DepartureTime = DateTime.Today.AddDays(7).AddHours(12),
                TripId = tripId.Value
            };

            var success = await _apiService.CreateAsync("transports", transport);
            if (success)
            {
                TempData["SuccessMessage"] = $"¡Transporte '{provider}' importado con éxito!";
            }
            else
            {
                TempData["ErrorMessage"] = "No se pudo importar el transporte.";
            }

            return RedirectToAction("Details", "Trips", new { id = tripId, searchDest = destination });
        }

        // POST: Search/ImportLeisure
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportLeisure(string name, decimal price, int? tripId, string destination)
        {
            if (tripId == null || tripId == 0)
            {
                var trips = await _apiService.GetListAsync<Trip>("trips");
                tripId = trips.FirstOrDefault()?.Id ?? 1;
            }

            var expense = new Expense
            {
                Description = $"Visita: {name}",
                Amount = price,
                Date = DateTime.Today.AddDays(8),
                PaidBy = "Grupo",
                TripId = tripId.Value
            };

            var success = await _apiService.CreateAsync("expenses", expense);
            if (success)
            {
                TempData["SuccessMessage"] = $"¡Actividad '{name}' importada como gasto con éxito!";
            }
            else
            {
                TempData["ErrorMessage"] = "No se pudo importar la actividad como gasto.";
            }

            return RedirectToAction("Details", "Trips", new { id = tripId, searchDest = destination });
        }
    }

    public class UnifiedSearchResult
    {
        public List<WebSearchResultItem> Lodgings { get; set; } = new List<WebSearchResultItem>();
        public List<WebSearchResultItem> Transports { get; set; } = new List<WebSearchResultItem>();
        public List<WebSearchResultItem> Leisures { get; set; } = new List<WebSearchResultItem>();
    }

    public class WebSearchResultItem
    {
        public string Name { get; set; } = "";
        public string Location { get; set; } = "";
        public decimal Price { get; set; }
        public double Rating { get; set; }
        public string ImageUrl { get; set; } = "";
        public string DeepLinkUrl { get; set; } = "";
        public string Category { get; set; } = "";
        public string Description { get; set; } = "";
    }
}
