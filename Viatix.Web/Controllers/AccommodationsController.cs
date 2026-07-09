using Microsoft.AspNetCore.Mvc;
using Viatix.Core.Entities;
using Viatix.Web.Services;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Viatix.Web.Controllers
{
    public class AccommodationsController : Controller
    {
        private readonly ApiService _apiService;

        // IMPORTANTE: Esta es la ruta hacia tu API backend. 
        // Asegúrate de que en Viatix.API el controlador se llame igual en su ruta.
        private const string Endpoint = "accommodations";

        public AccommodationsController(ApiService apiService)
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

        // 1. GET: Mostrar la lista de todos los alojamientos
        public async Task<IActionResult> Index()
        {
            var list = await _apiService.GetListAsync<Accommodation>(Endpoint);
            return View(list);
        }

        // 2. GET: Mostrar la pantalla (formulario) para crear uno nuevo
        public IActionResult Create()
        {
            return View();
        }

        // 3. POST: Recibir los datos del formulario y enviarlos a la API
        [HttpPost]
        [ValidateAntiForgeryToken] // Medida de seguridad obligatoria en MVC
        public async Task<IActionResult> Create(Accommodation accommodation)
        {
            if (ModelState.IsValid)
            {
                var success = await _apiService.CreateAsync(Endpoint, accommodation);
                if (success)
                    return RedirectToAction(nameof(Index)); // Si funciona, regresamos a la lista
            }
            return View(accommodation); // Si falla, recargamos el formulario mostrando errores
        }

        // 4. GET: Mostrar la pantalla para editar un alojamiento existente
        public async Task<IActionResult> Edit(int id)
        {
            var accommodation = await _apiService.GetByIdAsync<Accommodation>(Endpoint, id);
            if (accommodation == null) return NotFound();

            return View(accommodation);
        }

        // 5. POST: Enviar los datos modificados a la API
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Accommodation accommodation)
        {
            if (id != accommodation.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                var success = await _apiService.UpdateAsync(Endpoint, id, accommodation);
                if (success)
                    return RedirectToAction(nameof(Index));
            }
            return View(accommodation);
        }

        // 6. GET: Mostrar pantalla de confirmación antes de borrar
        public async Task<IActionResult> Delete(int id)
        {
            var accommodation = await _apiService.GetByIdAsync<Accommodation>(Endpoint, id);
            if (accommodation == null) return NotFound();

            return View(accommodation);
        }

        // 7. POST: Ejecutar la eliminación real
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var success = await _apiService.DeleteAsync(Endpoint, id);
            if (success)
                return RedirectToAction(nameof(Index));

            return View(); // En un entorno real, aquí podrías mandar a una vista de error
        }

        // 8. POST: Eliminar desde la vista de detalle del viaje y regresar al viaje
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFromTrip(int id, int tripId)
        {
            var success = await _apiService.DeleteAsync(Endpoint, id);
            if (success)
            {
                TempData["SuccessMessage"] = "Alojamiento eliminado con éxito.";
            }
            else
            {
                TempData["ErrorMessage"] = "No se pudo eliminar el alojamiento.";
            }
            return RedirectToAction("Details", "Trips", new { id = tripId });
        }
    }
}