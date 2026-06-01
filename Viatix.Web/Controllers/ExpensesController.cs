using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Viatix.Core.Entities;
using Viatix.Web.Services;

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

        // GET: Expenses
        public async Task<IActionResult> Index()
        {
            var list = await _apiService.GetListAsync<Expense>(Endpoint);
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
    }
}