using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SAYANG.Web.Models
{
    [Table("Reservations")]
    public class Reservation
    {
        [Key]
        public int ReservationId { get; set; }

        [Required]
        public int ListingId { get; set; }

        [Required]
        public int BuyerId { get; set; }

        [Required, Range(1, int.MaxValue)]
        public int QuantityReserved { get; set; }

        [Required, Column(TypeName = "decimal(10,2"), Range(0.00, 9999999999.99)]
        public int TotalAmount { get; set; }

        [Required, MaxLength(12)]
        public string PickUpCode { get; set; } = string.Empty;

        [Required]
        public DateTime PickUpFrom { get; set; }

        [Required]
        public DateTime PickUpBy { get; set; }

        [Required]
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTimeHelper.NowPh;

        [Required]
        public string RecipientName { get; set; } = string.Empty;

        [Required, Phone, MaxLength(13)]
        public string RecipientPhone { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string RecipientEmail { get; set; } = string.Empty;

        [ForeignKey(nameof(ListingId))]
        public SurplusListing SurplusListing { get; set; } = null!;

        [ForeignKey(nameof(BuyerId))]
        public Buyer Buyer { get; set; } = null!;
    }
}
