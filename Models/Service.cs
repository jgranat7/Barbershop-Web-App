using System.ComponentModel.DataAnnotations;

namespace BarbershopWebApp.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(5, 480)]
        public int DurationMinutes { get; set; }

        [Range(0.0, 1000.0)]
        public decimal Price { get; set; }
    }
}