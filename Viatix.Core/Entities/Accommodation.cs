namespace Viatix.Core.Entities
{
    public class Accommodation
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public decimal PricePerNight { get; set; }
        public string ImageUrl { get; set; }
        public string DeepLinkUrl { get; set; }
        
        public bool IsSelected { get; set; } = false;

        public int? TripId { get; set; }
        public Trip? Trip { get; set; }
    }
}