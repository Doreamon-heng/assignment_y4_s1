
using System.ComponentModel.DataAnnotations;

namespace ProductCrudApp.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [StringLength(60)]
        public string? Category { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue)]
        public int Stock { get; set; }
        
        [Display(Name = "Image")]
        public string? ProductImage { get; set; }   // e.g. "/ProductImages/xxxx.jpg"

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
