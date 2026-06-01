using System;
using System.Collections.Generic;
using System.Text;

namespace Viatix.Core.Entities
{
    public class Accommodation
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public decimal PricePerNight { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
    }
}
