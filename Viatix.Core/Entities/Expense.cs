using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Viatix.Core.Entities
{
    public class Expense
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(250)]
        public string Description { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        [StringLength(100)]
        public string PaidBy { get; set; }

        // --- RELACIÓN RELACIONAL (HACE FALTA) ---
        [Required]
        public int TripId { get; set; } // Llave foránea hacia la tabla Trip

        [ForeignKey("TripId")]
        public Trip? Trip { get; set; } // Propiedad de navegación
    }
}