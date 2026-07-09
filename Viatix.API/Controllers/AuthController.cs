using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viatix.API.Data;
using Viatix.Core.DTOs;
using Viatix.Core.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ViatixDbContext _context;
        private readonly IConfiguration _config;

        // Inyectamos la base de datos en el controlador
        public AuthController(ViatixDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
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

            // 3. Generar Token JWT
            var tokenHandler = new JwtSecurityTokenHandler();
            var keyStr = _config["Jwt:Key"] ?? "ClaveSuperSecretaDeViatix2026!Prototipo";
            var key = Encoding.UTF8.GetBytes(keyStr);
            var issuer = _config["Jwt:Issuer"] ?? "ViatixAPI";
            var audience = _config["Jwt:Audience"] ?? "ViatixClients";

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role ?? "Traveler")
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return Ok(new { 
                message = "Login successful.", 
                token = tokenString, 
                user = new { user.Id, user.Name, user.Email, user.Role }
            });
        }
    }
}