using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viatix.API.Data;
using Viatix.Core.DTOs;
using Viatix.Core.Entities;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        // Inyectamos la base de datos en el controlador
        public AuthController(ViatixDbContext context)
        {
            _context = context;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(UserRegistrationDto request)
        {
            // 1. Verificar si el correo ya existe en la base de datos
            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return BadRequest("User already exists.");
            }

            // 2. Encriptar la contraseña usando BCrypt
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            // 3. Crear el objeto User real
            var newUser = new User
            {
                Name = request.Name,
                Email = request.Email,
                PasswordHash = passwordHash,
                Role = "Traveler" // Rol por defecto
            };

            // 4. Guardar en SQL Server
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User registered successfully." });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(UserLoginDto request)
        {
            // 1. Buscar al usuario en la base de datos por su correo
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

            // Si el usuario no existe, devolvemos un error
            if (user == null)
            {
                return BadRequest("User not found.");
            }

            // 2. Comprobar si la contraseña coincide (BCrypt hace la magia matemática)
            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

            // Si la contraseña es incorrecta, devolvemos un error
            if (!isPasswordValid)
            {
                return BadRequest("Wrong password.");
            }

            // 3. Si todo es correcto, damos la bienvenida (Más adelante añadiremos Tokens aquí)
            return Ok(new { message = "Login successful. Welcome back, " + user.Name + "!" });
        }
    }
}