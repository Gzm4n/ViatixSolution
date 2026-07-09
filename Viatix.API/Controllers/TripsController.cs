using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using Viatix.API.Data; // Ajusta según dónde esté tu ViatixDbContext
using Viatix.Core.Entities;
using Microsoft.AspNetCore.Authorization;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TripsController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        public TripsController(ViatixDbContext context)
        {
            _context = context;
        }

        // GET: api/trips
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Trip>>> GetTrips()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int currentUserId))
            {
                // Devolver solo los viajes donde el usuario actual es miembro
                return await _context.TripMembers
                    .Where(m => m.UserId == currentUserId)
                    .Select(m => m.Trip)
                    .Where(t => t != null)
                    .ToListAsync();
            }
            return await _context.Trips.ToListAsync();
        }

        // GET: api/trips/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Trip>> GetTrip(int id)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int currentUserId))
            {
                var isMember = await _context.TripMembers.AnyAsync(m => m.TripId == id && m.UserId == currentUserId);
                if (!isMember)
                {
                    return Forbid();
                }
            }

            var trip = await _context.Trips.FindAsync(id);
            if (trip == null) return NotFound();
            return trip;
        }

        // POST: api/trips
        [HttpPost]
        public async Task<ActionResult<Trip>> PostTrip(Trip trip)
        {
            if (string.IsNullOrEmpty(trip.InviteCode))
            {
                trip.InviteCode = Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
            }

            _context.Trips.Add(trip);
            await _context.SaveChangesAsync();

            // Asociar al creador del viaje como Admin
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int currentUserId))
            {
                var member = new TripMember
                {
                    TripId = trip.Id,
                    UserId = currentUserId,
                    Role = "Admin"
                };
                _context.TripMembers.Add(member);
                await _context.SaveChangesAsync();
            }

            return CreatedAtAction(nameof(GetTrip), new { id = trip.Id }, trip);
        }

        // PUT: api/trips/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutTrip(int id, Trip trip)
        {
            if (id != trip.Id) return BadRequest();

            _context.Entry(trip).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Trips.Any(e => e.Id == id)) return NotFound();
                else throw;
            }

            return NoContent();
        }

        // DELETE: api/trips/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTrip(int id)
        {
            var trip = await _context.Trips.FindAsync(id);
            if (trip == null) return NotFound();

            // Eliminar de forma manual todos los registros relacionados para evitar conflictos de clave foránea (FK)
            var accommodations = await _context.Accommodations.Where(a => a.TripId == id).ToListAsync();
            _context.Accommodations.RemoveRange(accommodations);

            var transports = await _context.Transports.Where(t => t.TripId == id).ToListAsync();
            _context.Transports.RemoveRange(transports);

            var expenses = await _context.Expenses.Where(e => e.TripId == id).ToListAsync();
            _context.Expenses.RemoveRange(expenses);

            var members = await _context.TripMembers.Where(m => m.TripId == id).ToListAsync();
            _context.TripMembers.RemoveRange(members);

            _context.Trips.Remove(trip);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}