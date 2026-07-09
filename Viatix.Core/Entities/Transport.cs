using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Viatix.Core.Entities
{
    public class Transport
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(80)]
        public string Type { get; set; } // Ejemplo: Avión, Bus

        [Required]
        [StringLength(120)]
        public string Provider { get; set; } // Ejemplo: Iberia, Uber

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Required]
        public DateTime DepartureTime { get; set; }

        // --- RELACIÓN RELACIONAL (HACE FALTA) ---
        [Required]
        public int TripId { get; set; } // Llave foránea hacia la tabla Trip

        [ForeignKey("TripId")]
        public Trip? Trip { get; set; } // Propiedad de navegación
    }
}