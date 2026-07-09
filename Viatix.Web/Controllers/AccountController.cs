using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Viatix.Core.DTOs;

namespace Viatix.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly HttpClient _httpClient;

        public AccountController(HttpClient httpClient)
        {
            _httpClient = httpClient;
            // Configurar la URL base de la API directamente
            _httpClient.BaseAddress = new System.Uri("http://localhost:5272/api/");
        }

        // GET: Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(UserLoginDto model)
        {
            if (!ModelState.IsValid) return View(model);

            var response = await _httpClient.PostAsJsonAsync("auth/login", model);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResult>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    // Guardar el Token y datos en la sesión
                    HttpContext.Session.SetString("JWToken", result.Token);
                    HttpContext.Session.SetString("UserName", result.User?.Name ?? "Usuario");
                    HttpContext.Session.SetString("UserEmail", result.User?.Email ?? "");
                    HttpContext.Session.SetString("UserRole", result.User?.Role ?? "Traveler");
                    HttpContext.Session.SetInt32("UserId", result.User?.Id ?? 0);

                    return RedirectToAction("Index", "Trips");
                }
            }

            ModelState.AddModelError("", "Credenciales inválidas o error de servidor.");
            return View(model);
        }

        // GET: Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(UserRegistrationDto model)
        {
            if (!ModelState.IsValid) return View(model);

            var response = await _httpClient.PostAsJsonAsync("auth/register", model);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Registro exitoso. Inicia sesión.";
                return RedirectToAction(nameof(Login));
            }

            ModelState.AddModelError("", "Error al registrar el usuario o el correo ya existe.");
            return View(model);
        }

        // GET: Account/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction(nameof(Login));
        }
    }

    public class LoginResult
    {
        public string Message { get; set; }
        public string Token { get; set; }
        public UserResponseDto User { get; set; }
    }
}
