using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace IVY.Models
{
    public class GalleryItem
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Item Name is required")]
        [Display(Name = "Item Name")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Price is required")]
        [DataType(DataType.Currency)]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Color is required")]
        public string Color { get; set; }

        [Required(ErrorMessage = "Quantity is required")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "Image URL is required")]
        [Display(Name = "Image Path")]
        public string ImageUrl { get; set; }  // This gets saved to DB (path only)

        [NotMapped] // This ensures it won't be mapped to the database
        [Display(Name = "Upload Image")]
        public IFormFile ImageFile { get; set; }  // Used only during file upload

        [Required(ErrorMessage = "Category is required")]
        public string Category { get; set; }

        [Required(ErrorMessage = "Gender is required")]
        public string Gender { get; set; }
    }
}
