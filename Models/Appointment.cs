using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace BarbershopWebApp.Models
{
    public class Appointment 
    {
        public int Id { get; set; }

        [Required]
        public string ClientUserId { get; set; } = string.Empty;

        public IdentityUser? ClientUser { get; set; }

        public int ServiceId { get; set; }
        public Service? Service { get; set; }

        [Required]
        public DateTime StartDateTime { get; set; }

        [Required]
        public DateTime EndDateTime { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    }
}