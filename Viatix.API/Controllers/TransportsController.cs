using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using Viatix.API.Data;
using Viatix.Core;
using Viatix.Core.Entities;

namespace Viatix.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransportsController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        public TransportsController(ViatixDbContext context)
        {
            _context = context;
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
            return CreatedAtAction(nameof(GetTransport), new { id = transport.Id }, transport);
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
    }
}