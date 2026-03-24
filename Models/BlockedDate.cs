using System.ComponentModel.DataAnnotations;

namespace BarbershopWebApp.Models
{
    public class BlockedDate
    {
        public int Id { get; set; }

        [Required]
        public DateOnly Date { get; set; }

        [StringLength(200)]
        public string? Reason { get; set; }
    }
}