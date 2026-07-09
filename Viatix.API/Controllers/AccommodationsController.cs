using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Viatix.API.Data;
using Viatix.Core;
using Viatix.Core.Entities;
using Microsoft.AspNetCore.Authorization;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")] // Esto significa que la ruta será "api/accommodations"
    [ApiController]
    [Authorize]
    public class AccommodationsController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        // Inyectamos el contexto de la base de datos
        public AccommodationsController(ViatixDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Accommodation>>> GetAccommodations()
        {
            return await _context.Accommodations.ToListAsync();
        }
        // 2. GET: api/accommodations/5 (Obtener uno específico)
        [HttpGet("{id}")]
        public async Task<ActionResult<Accommodation>> GetAccommodation(int id)
        {
            var accommodation = await _context.Accommodations.FindAsync(id);

            if (accommodation == null)
            {
                return NotFound(); // Retorna un error 404 si no existe
            }

            return accommodation;
        }

        // 3. POST: api/accommodations (Crear nuevo)
        [HttpPost]
        public async Task<ActionResult<Accommodation>> PostAccommodation(Accommodation accommodation)
        {
            _context.Accommodations.Add(accommodation);
            await _context.SaveChangesAsync(); // Guarda los cambios en la BD física

            await LogActivityAsync(accommodation.TripId ?? 1, $"añadió el hospedaje '{accommodation.Name}'");

            // Retorna un código 201 (Creado) y la URL para consultar el nuevo recurso
            return CreatedAtAction(nameof(GetAccommodation), new { id = accommodation.Id }, accommodation);
        }

        // 4. PUT: api/accommodations/5 (Actualizar existente)
        [HttpPut("{id}")]
        public async Task<IActionResult> PutAccommodation(int id, Accommodation accommodation)
        {
            if (id != accommodation.Id)
            {
                return BadRequest(); // Error 400 si los IDs no coinciden
            }

            _context.Entry(accommodation).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AccommodationExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent(); // Código 204 (Éxito, sin contenido que devolver)
        }

        // 5. DELETE: api/accommodations/5 (Eliminar)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAccommodation(int id)
        {
            var accommodation = await _context.Accommodations.FindAsync(id);
            if (accommodation == null)
            {
                return NotFound();
            }

            _context.Accommodations.Remove(accommodation);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Método auxiliar para comprobar si existe en la BD
        private bool AccommodationExists(int id)
        {
            return _context.Accommodations.Any(e => e.Id == id);
        }

        private async Task LogActivityAsync(int tripId, string text)
        {
            var userName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "Usuario";
            var logExpense = new Expense
            {
                TripId = tripId,
                Description = $"Log: {userName} {text}",
                Amount = 0,
                Date = System.DateTime.Now,
                PaidBy = "Sistema"
            };
            _context.Expenses.Add(logExpense);
            await _context.SaveChangesAsync();
        }
    }
}