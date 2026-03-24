using System;
using System.Linq;
using System.Threading.Tasks;
using BarbershopWebApp.Data;
using BarbershopWebApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BarbershopWebApp.Pages.Barber.Appointments
{
    [Authorize(Roles = "Barber")]
    public class CreateModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CreateModel(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public SelectList ServiceOptions { get; set; } = default!;
        public SelectList ClientOptions { get; set; } = default!;

        [BindProperty]
        public Appointment Appointment { get; set; } = new Appointment
        {
            Status = AppointmentStatus.Pending,
            StartDateTime = new DateTime(
                DateTime.Now.Year,
                DateTime.Now.Month,
                DateTime.Now.Day,
                DateTime.Now.Hour,
                DateTime.Now.Minute,
                0)
        };

        public async Task<IActionResult> OnGetAsync()
        {
            await LoadDropdownsAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            await LoadDropdownsAsync();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == Appointment.ServiceId);
            if (service == null)
            {
                ModelState.AddModelError("Appointment.ServiceId", "Selected service was not found.");
                return Page();
            }

            var proposedStart = Appointment.StartDateTime;
            var proposedEnd = proposedStart.AddMinutes(service.DurationMinutes);

            if (proposedEnd <= proposedStart)
            {
                ModelState.AddModelError("Appointment.StartDateTime", "Invalid appointment time.");
                return Page();
            }

            if (Appointment.Status == AppointmentStatus.Approved)
            {
                if (proposedStart < DateTime.Now)
                {
                    ModelState.AddModelError("Appointment.Status", "You cannot approve an appointment in the past.");
                    return Page();
                }

                var overlapExists = await _context.Appointments.AnyAsync(a =>
                    a.Status == AppointmentStatus.Approved &&
                    proposedStart < a.EndDateTime &&
                    proposedEnd > a.StartDateTime);

                if (overlapExists)
                {
                    ModelState.AddModelError("Appointment.Status", "This appointment overlaps an existing approved appointment.");
                    return Page();
                }
            }

            Appointment.EndDateTime = proposedEnd;

            _context.Appointments.Add(Appointment);
            await _context.SaveChangesAsync();

            return RedirectToPage("./Index");
        }

        private async Task LoadDropdownsAsync()
        {
            var services = await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            var clients = await _userManager.GetUsersInRoleAsync("Client");

            ServiceOptions = new SelectList(services, "Id", "Name");
            ClientOptions = new SelectList(clients, "Id", "Email");
        }
    }
}