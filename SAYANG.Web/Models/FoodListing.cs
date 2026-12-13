using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SAYANG.Web.Models
{
    [Table("FoodListings")]
    public class FoodListing
    {
        [Key]
        public int ListingId { get; set; }

        [Required]
        public int StoreId { get; set; }

        [Required, MaxLength(150)]
        public string FoodName { get; set; } = string.Empty;

        [MaxLength(1000)]
        [Required]
        public string Description { get; set; } = string.Empty;

        [Required, Range(1, int.MaxValue)]
        public int QuantityTotal { get; set; }

        [Required, Range(0, int.MaxValue)]
        public int QuantityReserved { get; set; }

        [Required, Column(TypeName = "decimal(10,2)"), Range(0.00, 9999999999.99)]
        public decimal OriginalPrice { get; set; }

        [Required, Column(TypeName = "decimal(10,2)"), Range(0.00, 9999999999.99)]
        public decimal DiscountedPrice { get; set; }

        [Required]
        public TimeOnly PickUpFrom { get; set; }

        [Required]
        public TimeOnly PickUpBy { get; set; }

        [Required]
        public ListingStatus Status { get; set; } = ListingStatus.Available;

        [DisplayFormat(DataFormatString = "{0:dd MMM yyyy · hh:mm tt}", ApplyFormatInEditMode = true)]
        [Required]
        public DateTime ExpiryAt { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTimeHelper.NowPh;

        [ForeignKey(nameof(StoreId))]
        [ValidateNever]
        public Store Store { get; set; } = null!;

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
