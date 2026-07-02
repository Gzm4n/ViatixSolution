using System;
using System.ComponentModel.DataAnnotations;

namespace Viatix.Core.Entities
{
    public class Trip
    {
        [Key] // Llave primaria explícita
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Destination { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } // Ejemplo: "Planificado", "En Curso", "Completado"

        [StringLength(10)]
        public string? InviteCode { get; set; }
    }
}