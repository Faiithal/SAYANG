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
        [Display(Name = "Store")]
        public int StoreId { get; set; }

        [Required, MaxLength(150)]
        [Display(Name = "Food name")]
        public string FoodName { get; set; } = string.Empty;

        [MaxLength(1000)]
        [Required]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [Required, Range(1, int.MaxValue)]
        [Display(Name = "Total quantity")]
        public int QuantityTotal { get; set; }

        [Required, Range(0, int.MaxValue)]
        [Display(Name = "Reserved quantity")]
        public int QuantityReserved { get; set; }

        [Required, Column(TypeName = "decimal(10,2)"), Range(0.00, 9999999999.99)]
        [Display(Name = "Original price")]
        public decimal OriginalPrice { get; set; }

        [Required, Column(TypeName = "decimal(10,2)"), Range(0.00, 9999999999.99)]
        [Display(Name = "Surplus price")]
        public decimal DiscountedPrice { get; set; }

        [Required]
        [Display(Name = "Pickup from")]
        public TimeOnly PickUpFrom { get; set; }

        [Required]
        [Display(Name = "Pickup until")]
        public TimeOnly PickUpBy { get; set; }

        [Required]
        [Display(Name = "Status")]
        public ListingStatus Status { get; set; } = ListingStatus.Available;

        [DisplayFormat(DataFormatString = "{0:dd MMM yyyy · hh:mm tt}", ApplyFormatInEditMode = true)]
        [Required]
        [Display(Name = "Expiration date and time")]
        public DateTime ExpiryAt { get; set; }

        [Required]
        [Display(Name = "Created at")]
        public DateTime CreatedAt { get; set; } = DateTimeHelper.NowPh;

        [ForeignKey(nameof(StoreId))]
        [ValidateNever]
        public Store Store { get; set; } = null!;

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
