using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Viatix.Core.Entities;
using Viatix.Web.Services;
using Microsoft.AspNetCore.Http;

namespace Viatix.Web.Controllers
{
    public class TripsController : Controller
    {
        private readonly ApiService _apiService;
        private const string Endpoint = "trips"; // Sincronizado con la API

        public TripsController(ApiService apiService)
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

        // GET: Trips
        public async Task<IActionResult> Index()
        {
            var list = await _apiService.GetListAsync<Trip>(Endpoint);
            return View(list);
        }

        // GET: Trips/Details/5?searchDest=Paris
        public async Task<IActionResult> Details(int id, string searchDest)
        {
            var trip = await _apiService.GetByIdAsync<Trip>(Endpoint, id);
            if (trip == null) return NotFound();

            // 1. Alojamientos del viaje
            var accommodations = await _apiService.GetListAsync<Accommodation>("accommodations") ?? new System.Collections.Generic.List<Accommodation>();
            ViewBag.Accommodations = accommodations.Where(a => a.TripId == id).ToList();

            // 2. Transportes del viaje
            var transports = await _apiService.GetListAsync<Transport>("transports") ?? new System.Collections.Generic.List<Transport>();
            ViewBag.Transports = transports.Where(t => t.TripId == id).ToList();

            // 3. Gastos del viaje
            var expenses = await _apiService.GetListAsync<Expense>("expenses") ?? new System.Collections.Generic.List<Expense>();
            ViewBag.Expenses = expenses.Where(e => e.TripId == id).ToList();

            // 4. Liquidación optimizada (Splitwise)
            var settlement = await _apiService.GetSettlementAsync(id);
            ViewBag.Settlement = settlement;

            // 4.5. Colaboradores del viaje
            var members = await _apiService.GetListAsync<WebTripMemberDto>($"tripmembers/trip/{id}") ?? new System.Collections.Generic.List<WebTripMemberDto>();
            ViewBag.Members = members;

            // 5. Búsqueda local e integración (Cero Costo)
            ViewBag.SearchDest = searchDest;
            var searchResults = new UnifiedSearchResult();
            if (!string.IsNullOrEmpty(searchDest))
            {
                try
                {
                    searchResults.Lodgings = await _apiService.GetSearchListAsync<WebSearchResultItem>($"search/lodging?query={System.Uri.EscapeDataString(searchDest)}");
                    searchResults.Transports = await _apiService.GetSearchListAsync<WebSearchResultItem>($"search/transport?from=Quito&to={System.Uri.EscapeDataString(searchDest)}&date={System.DateTime.Today.AddDays(7):yyyy-MM-dd}");
                    searchResults.Leisures = await _apiService.GetSearchListAsync<WebSearchResultItem>($"search/leisure?query={System.Uri.EscapeDataString(searchDest)}");
                }
                catch (System.Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Search error in Details: {ex.Message}");
                }
            }
            ViewBag.SearchResults = searchResults;

            return View(trip);
        }

        // GET: Trips/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Trips/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Trip trip)
        {
            if (ModelState.IsValid)
            {
                var success = await _apiService.CreateAsync(Endpoint, trip);
                if (success) return RedirectToAction(nameof(Index));
            }
            return View(trip);
        }

        // GET: Trips/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var trip = await _apiService.GetByIdAsync<Trip>(Endpoint, id);
            if (trip == null) return NotFound();
            return View(trip);
        }

        // POST: Trips/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Trip trip)
        {
            if (id != trip.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                var success = await _apiService.UpdateAsync(Endpoint, id, trip);
                if (success) return RedirectToAction(nameof(Index));
            }
            return View(trip);
        }

        // GET: Trips/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var trip = await _apiService.GetByIdAsync<Trip>(Endpoint, id);
            if (trip == null) return NotFound();
            return View(trip);
        }

        // POST: Trips/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _apiService.DeleteAsync(Endpoint, id);
            if (success) return RedirectToAction(nameof(Index));
            return View();
        }

        // POST: Trips/PlanWithIA
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlanWithIA(string destination, int peopleCount, DateTime startDate, DateTime endDate, decimal budget, string travelStyle)
        {
            using var client = new HttpClient();
            client.BaseAddress = new System.Uri("http://localhost:5272/api/");
            
            var reqDto = new {
                Destination = destination,
                PeopleCount = peopleCount,
                StartDate = startDate,
                EndDate = endDate,
                Budget = budget,
                TravelStyle = travelStyle
            };

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            try
            {
                var response = await client.PostAsJsonAsync("recomendaciones/planificar", reqDto);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<IaPlanResult>();
                    if (result != null)
                    {
                        TempData["SuccessMessage"] = $"¡Viaje inteligente a '{destination}' creado con éxito por el Agente de IA!";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error PlanWithIA: {ex.Message}");
            }

            TempData["ErrorMessage"] = "No se pudo generar la planificación con IA. Comprueba el presupuesto o la conexión.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Trips/JoinTrip
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> JoinTrip(string inviteCode)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null || userId == 0)
            {
                return RedirectToAction("Login", "Account");
            }

            using var client = new HttpClient();
            client.BaseAddress = new System.Uri("http://localhost:5272/api/");

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            var requestBody = new
            {
                UserId = userId.Value,
                InviteCode = inviteCode
            };

            try
            {
                var response = await client.PostAsJsonAsync("tripmembers/join", requestBody);
                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] = "¡Te has unido al viaje con éxito!";
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    TempData["ErrorMessage"] = $"No se pudo unir al viaje: {error}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error JoinTrip: {ex.Message}");
                TempData["ErrorMessage"] = "Error al intentar conectar con el servidor de la API.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Trips/Chat
        [HttpPost]
        public async Task<IActionResult> Chat(int id, string message)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return Unauthorized();

            using var client = new HttpClient();
            client.BaseAddress = new System.Uri("http://localhost:5272/api/");

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            try
            {
                var response = await client.PostAsJsonAsync($"recomendaciones/chat/{id}", new { Message = message });
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
                    return Json(new { success = true, reply = result?.Reply });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error chat proxy: {ex.Message}");
            }

            return Json(new { success = false, reply = "No se pudo conectar con el servidor de chat de la IA." });
        }

        // POST: Trips/UpdateMemberRole
        [HttpPost]
        public async Task<IActionResult> UpdateMemberRole(int memberId, string role)
        {
            using var client = new HttpClient();
            client.BaseAddress = new System.Uri("http://localhost:5272/api/");

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            try
            {
                var response = await client.PutAsJsonAsync($"tripmembers/{memberId}/role", new { Role = role });
                if (response.IsSuccessStatusCode)
                {
                    return Json(new { success = true, message = "Permisos actualizados con éxito." });
                }
                var error = await response.Content.ReadAsStringAsync();
                return Json(new { success = false, message = error });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Trips/RemoveMember
        [HttpPost]
        public async Task<IActionResult> RemoveMember(int memberId)
        {
            using var client = new HttpClient();
            client.BaseAddress = new System.Uri("http://localhost:5272/api/");

            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            try
            {
                var response = await client.DeleteAsync($"tripmembers/{memberId}");
                if (response.IsSuccessStatusCode)
                {
                    return Json(new { success = true, message = "Miembro revocado con éxito." });
                }
                var error = await response.Content.ReadAsStringAsync();
                return Json(new { success = false, message = error });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private class IaPlanResult
        {
            public int TripId { get; set; }
        }
    }

    public class WebTripMemberDto
    {
        public int Id { get; set; }
        public int TripId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = "";
        public string UserEmail { get; set; } = "";
        public string Role { get; set; } = "";
    }

    public class ChatResponse
    {
        public string Reply { get; set; } = "";
    }
}