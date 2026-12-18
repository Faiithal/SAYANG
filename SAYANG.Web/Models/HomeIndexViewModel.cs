namespace SAYANG.Web.Models
{
    public class HomeIndexViewModel
    {
        public List<FoodRescueItem> FeaturedListings { get; set; } = new();
        public List<RescueStep> Steps { get; set; } = new();
    }

    public class FoodRescueItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string StoreName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal OriginalPrice { get; set; }
        public int DiscountPercent { get; set; }
        public int QuantityAvailable { get; set; }
        public string UnitLabel { get; set; } = string.Empty;
        public string PickupWindow { get; set; } = string.Empty;
    }

    public class RescueStep
    {
        public string Number { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }
}