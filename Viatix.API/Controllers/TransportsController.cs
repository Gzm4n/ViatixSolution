using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using Viatix.API.Data;
using Viatix.Core;
using Viatix.Core.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TransportsController : ControllerBase
    {
        private readonly ViatixDbContext _context;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<Viatix.API.Hubs.NotificationHub> _hubContext;

        public TransportsController(ViatixDbContext context, Microsoft.AspNetCore.SignalR.IHubContext<Viatix.API.Hubs.NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // GET: api/transports
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Transport>>> GetTransports()
        {
            return await _context.Transports.ToListAsync();
        }

        // GET: api/transports/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Transport>> GetTransport(int id)
        {
            var transport = await _context.Transports.FindAsync(id);
            if (transport == null) return NotFound();
            return transport;
        }

        // POST: api/transports
        [HttpPost]
        public async Task<ActionResult<Transport>> PostTransport(Transport transport)
        {
            _context.Transports.Add(transport);
            await _context.SaveChangesAsync();

            await LogActivityAsync(transport.TripId, $"añadió el transporte '{transport.Type}' ({transport.Provider})");

            // Emitir alerta a través del Hub
            await _hubContext.Clients.Group($"Trip_{transport.TripId}")
                .SendAsync("ReceiveNotification", $"🚌 Nuevo itinerario: {transport.Type} por {transport.Provider} (${transport.Price:N2})");

            return CreatedAtAction(nameof(GetTransport), new { id = transport.Id }, transport);
        }

        // PUT: api/transports/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutTransport(int id, Transport transport)
        {
            if (id != transport.Id) return BadRequest();

            _context.Entry(transport).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Transports.Any(e => e.Id == id)) return NotFound();
                else throw;
            }

            return NoContent();
        }

        // DELETE: api/transports/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTransport(int id)
        {
            var transport = await _context.Transports.FindAsync(id);
            if (transport == null) return NotFound();

            _context.Transports.Remove(transport);
            await _context.SaveChangesAsync();
            return NoContent();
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