using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viatix.API.Data;
using Viatix.Core.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        public UsersController(ViatixDbContext context)
        {
            _context = context;
        }

        // Endpoint para LEER (Read) todos los usuarios
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            // Buscamos a los usuarios y los transformamos en nuestro DTO seguro
            var users = await _context.Users
                .Select(u => new UserResponseDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    Email = u.Email,
                    Role = u.Role
                })
                .ToListAsync();

            return Ok(users);
        }
        // Endpoint para ACTUALIZAR (Update)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, UserUpdateDto request)
        {
            // 1. Buscamos al usuario por su ID
            var user = await _context.Users.FindAsync(id);

            // Si no existe, devolvemos un error 404 Not Found
            if (user == null)
            {
                return NotFound("User not found.");
            }

            // 2. Modificamos sus datos con lo que nos llega en el DTO
            user.Name = request.Name;
            user.Email = request.Email;

            // 3. Guardamos los cambios en SQL Server
            await _context.SaveChangesAsync();

            return Ok(new { message = "User updated successfully." });
        }

        // Endpoint para ELIMINAR (Delete)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            // 1. Buscamos al usuario por su ID
            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                return NotFound("User not found.");
            }

            // 2. Lo removemos de la base de datos
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User deleted successfully." });
        }

    }
}