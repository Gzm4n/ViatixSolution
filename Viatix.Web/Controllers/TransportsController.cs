using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Viatix.Core.Entities;
using Viatix.Web.Services;
using Microsoft.AspNetCore.Http;

namespace Viatix.Web.Controllers
{
    public class TransportsController : Controller
    {
        private readonly ApiService _apiService;
        private const string Endpoint = "transports"; // Usando la ruta segura api/

        public TransportsController(ApiService apiService)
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

        // GET: Transports
        public async Task<IActionResult> Index()
        {
            var list = await _apiService.GetListAsync<Transport>(Endpoint);
            return View(list);
        }

        // GET: Transports/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Transports/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Transport transport)
        {
            if (ModelState.IsValid)
            {
                var success = await _apiService.CreateAsync(Endpoint, transport);
                if (success) return RedirectToAction(nameof(Index));
            }
            return View(transport);
        }

        // GET: Transports/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var transport = await _apiService.GetByIdAsync<Transport>(Endpoint, id);
            if (transport == null) return NotFound();
            return View(transport);
        }

        // POST: Transports/Delete/5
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