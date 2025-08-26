using System;
using System.ComponentModel.DataAnnotations;

namespace IVY.Models
{
    public class CartItem
    {
        [Key]
        public int CartItemId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [Required]
        [DataType(DataType.Currency)]
        public decimal Price { get; set; }

        [Required]
        [StringLength(50)]
        public string Color { get; set; }

        [Required]
        public int Quantity { get; set; }

        [StringLength(255)]
        [Display(Name = "Image URL")]
        public string ImageUrl { get; set; }

        [StringLength(50)]
        public string Category { get; set; }

        [Display(Name = "Added At")]
        public DateTime AddedAt { get; set; } = DateTime.Now;
    }
}
