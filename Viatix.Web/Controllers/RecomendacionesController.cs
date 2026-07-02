using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Viatix.Web.Services;

namespace Viatix.Web.Controllers
{
    public class RecomendacionesController : Controller
    {
        private readonly HttpClient _httpClient;

        public RecomendacionesController(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _httpClient.BaseAddress = new System.Uri("http://localhost:5272/api/");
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

        // GET: Recomendaciones?onlyFree=false&petFriendly=false&category=Todos
        public async Task<IActionResult> Index(bool onlyFree = false, bool petFriendly = false, string category = "Todos")
        {
            // Usamos coordenadas por defecto en Miami para el viaje sembrado
            double lat = 25.7617;
            double lng = -80.1918;

            var url = $"recomendaciones?lat={lat}&lng={lng}&onlyFree={onlyFree}&petFriendly={petFriendly}&category={category}";
            
            try
            {
                var result = await _httpClient.GetFromJsonAsync<RecomendacionesResult>(url);
                ViewBag.OnlyFree = onlyFree;
                ViewBag.PetFriendly = petFriendly;
                ViewBag.Category = category;
                return View(result ?? new RecomendacionesResult());
            }
            catch
            {
                return View(new RecomendacionesResult());
            }
        }
    }

    public class RecomendacionesResult
    {
        public string Engine { get; set; } = "Local Context";
        public List<AttractionSpotWeb> Attractions { get; set; } = new List<AttractionSpotWeb>();
    }

    public class AttractionSpotWeb
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public bool IsFree { get; set; }
        public bool IsPetFriendly { get; set; }
        public double DistanceKm { get; set; }
        public double Rating { get; set; }
        public string ImageUrl { get; set; }
        public string Description { get; set; }
    }
}
