using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Viatix.API.Data;
using Viatix.Core.Entities;
using Microsoft.AspNetCore.Authorization;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TripMembersController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        public TripMembersController(ViatixDbContext context)
        {
            _context = context;
        }

        // GET: api/tripmembers/trip/1
        [HttpGet("trip/{tripId}")]
        public async Task<IActionResult> GetTripMembers(int tripId)
        {
            var members = await _context.TripMembers
                .Where(tm => tm.TripId == tripId)
                .Include(tm => tm.User)
                .Select(tm => new {
                    tm.Id,
                    tm.TripId,
                    tm.UserId,
                    UserName = tm.User != null ? tm.User.Name : "Desconocido",
                    UserEmail = tm.User != null ? tm.User.Email : "",
                    tm.Role
                })
                .ToListAsync();

            return Ok(members);
        }

        // POST: api/tripmembers/generate-invite-code/1
        [HttpPost("generate-invite-code/{tripId}")]
        public async Task<IActionResult> GenerateInviteCode(int tripId)
        {
            var trip = await _context.Trips.FindAsync(tripId);
            if (trip == null) return NotFound("Trip not found.");

            // Generar un código único aleatorio tipo VTX-38A
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            string code = "VTX-" + new string(Enumerable.Repeat(chars, 6)
                .Select(s => s[random.Next(s.Length)]).ToArray());

            trip.InviteCode = code;
            await _context.SaveChangesAsync();

            return Ok(new { inviteCode = code });
        }

        // POST: api/tripmembers/join
        [HttpPost("join")]
        public async Task<IActionResult> JoinTrip([FromBody] JoinTripRequest request)
        {
            // 1. Buscar viaje por código de invitación
            var trip = await _context.Trips.FirstOrDefaultAsync(t => t.InviteCode == request.InviteCode);
            if (trip == null) return NotFound("Código de invitación inválido.");

            // 2. Verificar si el usuario ya es miembro
            var existing = await _context.TripMembers.FirstOrDefaultAsync(tm => tm.TripId == trip.Id && tm.UserId == request.UserId);
            if (existing != null) return BadRequest("El usuario ya es miembro de este viaje.");

            // 3. Crear el nuevo miembro con rol "ReadOnly" por defecto
            var member = new TripMember
            {
                TripId = trip.Id,
                UserId = request.UserId,
                Role = "ReadOnly"
            };

            _context.TripMembers.Add(member);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Te has unido al viaje con éxito.", tripId = trip.Id, destination = trip.Destination });
        }

        // PUT: api/tripmembers/5/role
        [HttpPut("{id}/role")]
        public async Task<IActionResult> UpdateMemberRole(int id, [FromBody] UpdateRoleRequest request)
        {
            var member = await _context.TripMembers.FindAsync(id);
            if (member == null) return NotFound("Participante no encontrado.");

            if (request.Role != "Admin" && request.Role != "Editor" && request.Role != "ReadOnly")
            {
                return BadRequest("Rol inválido. Debe ser Admin, Editor o ReadOnly.");
            }

            member.Role = request.Role;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Permisos actualizados con éxito." });
        }

        // DELETE: api/tripmembers/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoveMember(int id)
        {
            var member = await _context.TripMembers.FindAsync(id);
            if (member == null) return NotFound("Participante no encontrado.");

            _context.TripMembers.Remove(member);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Participante revocado del viaje con éxito." });
        }
    }

    public class JoinTripRequest
    {
        public int UserId { get; set; }
        public string InviteCode { get; set; }
    }

    public class UpdateRoleRequest
    {
        public string Role { get; set; }
    }
}
