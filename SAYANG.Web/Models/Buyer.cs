using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace SAYANG.Web.Models
{
    [Table("Buyers")]
    public class Buyer
    {
        [Key]
        public int BuyerId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTimeHelper.NowPh;

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
