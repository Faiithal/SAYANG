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

        // Stored as a hash. DataType/MinLength affect validation and the rendered input only, not the column.
        [Required, DataType(DataType.Password)]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        // Form-only confirmation field; NotMapped keeps it out of the Buyers table
        [NotMapped]
        [Required, DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public DateTime CreatedAt { get; set; } = DateTimeHelper.NowPh;

        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
