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
    [Route("api/[controller]")] // Ruta directa: "expenses"
    [ApiController]
    [Authorize]
    public class ExpensesController : ControllerBase
    {
        private readonly ViatixDbContext _context;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<Viatix.API.Hubs.NotificationHub> _hubContext;

        public ExpensesController(ViatixDbContext context, Microsoft.AspNetCore.SignalR.IHubContext<Viatix.API.Hubs.NotificationHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // GET: /expenses
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Expense>>> GetExpenses()
        {
            return await _context.Expenses.ToListAsync();
        }

        // GET: /expenses/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Expense>> GetExpense(int id)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();
            return expense;
        }

        // POST: /expenses
        [HttpPost]
        public async Task<ActionResult<Expense>> PostExpense(Expense expense)
        {
            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync();

            // Emitir alerta a través del Hub
            await _hubContext.Clients.Group($"Trip_{expense.TripId}")
                .SendAsync("ReceiveNotification", $"💰 Nuevo gasto: ${expense.Amount:N2} por {expense.PaidBy} ({expense.Description})");

            return CreatedAtAction(nameof(GetExpense), new { id = expense.Id }, expense);
        }

        // PUT: /expenses/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutExpense(int id, Expense expense)
        {
            if (id != expense.Id) return BadRequest();

            _context.Entry(expense).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Expenses.Any(e => e.Id == id)) return NotFound();
                else throw;
            }

            return NoContent();
        }

        // DELETE: /expenses/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteExpense(int id)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/expenses/trip/1/settlement
        [HttpGet("trip/{tripId}/settlement")]
        [AllowAnonymous] // Permitir llamadas locales de prueba
        public async Task<IActionResult> GetSettlement(int tripId)
        {
            var expenses = await _context.Expenses
                .Where(e => e.TripId == tripId)
                .ToListAsync();

            if (!expenses.Any())
            {
                return Ok(new { totalAmount = 0, sharePerPerson = 0, balances = new object[0], transfers = new object[0] });
            }

            var total = expenses.Sum(e => e.Amount);
            
            // Agrupar gastos por pagador
            var paidByUser = expenses
                .GroupBy(e => e.PaidBy)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            // Obtener participantes (si no hay miembros en TripMembers, usamos los pagadores únicos)
            var members = await _context.TripMembers
                .Where(tm => tm.TripId == tripId)
                .Include(tm => tm.User)
                .Select(tm => tm.User != null ? tm.User.Name : "Desconocido")
                .Distinct()
                .ToListAsync();

            var participants = members.Any() ? members : paidByUser.Keys.ToList();
            if (!participants.Any())
            {
                return Ok(new { totalAmount = total, sharePerPerson = total, balances = new object[0], transfers = new object[0] });
            }

            // Inicializar balance para cada participante
            var balances = participants.ToDictionary(p => p, p => 0m);
            foreach (var payer in paidByUser)
            {
                if (balances.ContainsKey(payer.Key))
                {
                    balances[payer.Key] = payer.Value;
                }
                else
                {
                    balances.Add(payer.Key, payer.Value);
                }
            }

            var share = total / balances.Count;

            // Calcular saldo neto de cada persona (Pagado - Cuota)
            var netBalances = new System.Collections.Generic.List<KeyValuePair<string, decimal>>();
            foreach (var b in balances)
            {
                netBalances.Add(new KeyValuePair<string, decimal>(b.Key, b.Value - share));
            }

            // Separar deudores (net < 0) y acreedores (net > 0)
            var debtors = netBalances.Where(x => x.Value < 0).Select(x => new PersonBalance { Name = x.Key, Amount = -x.Value }).OrderByDescending(x => x.Amount).ToList();
            var creditors = netBalances.Where(x => x.Value > 0).Select(x => new PersonBalance { Name = x.Key, Amount = x.Value }).OrderByDescending(x => x.Amount).ToList();

            var transfers = new System.Collections.Generic.List<TransferDto>();

            int dIndex = 0, cIndex = 0;
            while (dIndex < debtors.Count && cIndex < creditors.Count)
            {
                var debtor = debtors[dIndex];
                var creditor = creditors[cIndex];

                var amountToTransfer = Math.Min(debtor.Amount, creditor.Amount);

                transfers.Add(new TransferDto
                {
                    From = debtor.Name,
                    To = creditor.Name,
                    Amount = Math.Round(amountToTransfer, 2)
                });

                debtor.Amount -= amountToTransfer;
                creditor.Amount -= amountToTransfer;

                if (debtor.Amount < 0.01m) dIndex++;
                if (creditor.Amount < 0.01m) cIndex++;
            }

            return Ok(new
            {
                totalAmount = total,
                sharePerPerson = Math.Round(share, 2),
                balances = balances.Select(b => new { name = b.Key, paid = b.Value, net = Math.Round(b.Value - share, 2) }),
                transfers = transfers
            });
        }

        private class PersonBalance
        {
            public string Name { get; set; }
            public decimal Amount { get; set; }
        }

        private class TransferDto
        {
            public string From { get; set; }
            public string To { get; set; }
            public decimal Amount { get; set; }
        }
    }
}