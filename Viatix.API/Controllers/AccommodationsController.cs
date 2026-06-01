using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viatix.API.Data;
using Viatix.Core.Entities;

namespace Viatix.API.Controllers
{
    // [ApiController] le indica a .NET que este controlador se comportará como una API
    [Route("api/[controller]")]
    [ApiController]
    public class AccommodationsController : ControllerBase
    {
        private readonly ViatixDbContext _context;

        public AccommodationsController(ViatixDbContext context)
        {
            _context = context;
        }

        // GET: api/Accommodations
        // Este método devuelve la lista completa de alojamientos
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Accommodation>>> GetAccommodations()
        {
            
            return await _context.Accommodations.ToListAsync();
        }

        // GET: api/Accommodations/5
        // Este método devuelve un solo alojamiento por su ID
        [HttpGet("{id}")]
        public async Task<ActionResult<Accommodation>> GetAccommodation(int id)
        {
            var accommodation = await _context.Accommodations.FindAsync(id);

            if (accommodation == null)
            {
                return NotFound();
            }

            return accommodation;
        }
    }
}