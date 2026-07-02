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
    }
}