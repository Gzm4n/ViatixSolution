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
    }
}