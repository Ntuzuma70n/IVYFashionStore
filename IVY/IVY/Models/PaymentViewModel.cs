using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace IVY.Models
{
    public class PaymentViewModel
    {
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();

        [Display(Name = "Item Description")]
        public string ItemName { get; set; }

        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [Display(Name = "Full Name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; }
    }
}
