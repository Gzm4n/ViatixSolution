using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Viatix.Core.Entities;
using Viatix.Web.Services;
using Microsoft.AspNetCore.Http;

namespace Viatix.Web.Controllers
{
    public class ExpensesController : Controller
    {
        private readonly ApiService _apiService;
        private const string Endpoint = "expenses"; // Sincronizado con la API libre de "api/"

        public ExpensesController(ApiService apiService)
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

        // GET: Expenses
        public async Task<IActionResult> Index()
        {
            var list = await _apiService.GetListAsync<Expense>(Endpoint);
            var settlement = await _apiService.GetSettlementAsync(1); // Cargar datos del viaje de prueba sembrado
            ViewBag.Settlement = settlement;
            return View(list);
        }

        // GET: Expenses/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Expenses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Expense expense)
        {
            if (ModelState.IsValid)
            {
                var success = await _apiService.CreateAsync(Endpoint, expense);
                if (success) return RedirectToAction(nameof(Index));
            }
            return View(expense);
        }

        // GET: Expenses/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var expense = await _apiService.GetByIdAsync<Expense>(Endpoint, id);
            if (expense == null) return NotFound();
            return View(expense);
        }

        // POST: Expenses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Expense expense)
        {
            if (id != expense.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                var success = await _apiService.UpdateAsync(Endpoint, id, expense);
                if (success)
                {
                    TempData["SuccessMessage"] = "Gasto actualizado con éxito.";
                    if (expense.TripId > 0)
                        return RedirectToAction("Details", "Trips", new { id = expense.TripId });
                    return RedirectToAction(nameof(Index));
                }
            }
            return View(expense);
        }

        // GET: Expenses/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var expense = await _apiService.GetByIdAsync<Expense>(Endpoint, id);
            if (expense == null) return NotFound();
            return View(expense);
        }

        // POST: Expenses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _apiService.DeleteAsync(Endpoint, id);
            if (success) return RedirectToAction(nameof(Index));
            return View();
        }

        // POST: Expenses/DeleteFromTrip — eliminar desde la vista de detalle y redirigir de regreso al viaje
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFromTrip(int id, int tripId)
        {
            var success = await _apiService.DeleteAsync(Endpoint, id);
            if (success)
            {
                TempData["SuccessMessage"] = "Elemento eliminado con éxito.";
            }
            else
            {
                TempData["ErrorMessage"] = "No se pudo eliminar el elemento.";
            }
            return RedirectToAction("Details", "Trips", new { id = tripId });
        }

        // POST: Expenses/AddManualActivity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddManualActivity(int tripId, string description, decimal amount, System.DateTime date, string paidBy)
        {
            // Arregla el prefijo: si viene "Liquidación:" no lo sobreescribimos
            string prefix = description.StartsWith("Visita:") || description.StartsWith("Actividad:") || description.StartsWith("Liquidación:")
                ? description
                : $"Visita: {description}";

            var expense = new Expense
            {
                TripId = tripId,
                Description = prefix,
                Amount = amount,
                Date = date,
                PaidBy = string.IsNullOrEmpty(paidBy) ? "Grupo" : paidBy
            };

            var success = await _apiService.CreateAsync(Endpoint, expense);
            if (success)
            {
                TempData["SuccessMessage"] = $"¡Actividad '{description}' agregada con éxito!";
            }
            else
            {
                TempData["ErrorMessage"] = "No se pudo agregar la actividad.";
            }

            return RedirectToAction("Details", "Trips", new { id = tripId });
        }
    }
}