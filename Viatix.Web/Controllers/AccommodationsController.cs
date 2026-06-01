using Microsoft.AspNetCore.Mvc;
using Viatix.Core.Entities;
using Viatix.Web.Services;

namespace Viatix.Web.Controllers
{
    public class AccommodationsController : Controller
    {
        private readonly ApiService _apiService;

        public AccommodationsController(ApiService apiService)
        {
            _apiService = apiService;
        }

        public async Task<IActionResult> Index()
        {
            // Llama a la API para obtener la lista
            var list = await _apiService.GetListAsync<Accommodation>("Accommodations");
            // Envía la lista a la vista (Index.cshtml)
            return View(list);
        }
    }
}