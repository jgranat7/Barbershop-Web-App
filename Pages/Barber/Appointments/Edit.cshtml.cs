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
    public class EditModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public EditModel(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public SelectList ServiceOptions { get; set; } = default!;
        public SelectList ClientOptions { get; set; } = default!;

        [BindProperty]
        public Appointment Appointment { get; set; } = default!;

        public string ClientEmailDisplay { get; set; } = "(Unknown)";

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.ClientUser)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(a => a.Id == id.Value);

            if (appointment == null)
            {
                return NotFound();
            }

            Appointment = appointment;

            ClientEmailDisplay = Appointment.ClientUser != null && !string.IsNullOrWhiteSpace(Appointment.ClientUser.Email)
                ? Appointment.ClientUser.Email
                : "(Unknown)";

            await LoadDropdownsAsync(Appointment.ServiceId, Appointment.ClientUserId);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(Appointment.ServiceId, Appointment.ClientUserId);

                // display email
                var user = await _userManager.FindByIdAsync(Appointment.ClientUserId);
                ClientEmailDisplay = user != null && !string.IsNullOrWhiteSpace(user.Email) ? user.Email : "(Unknown)";

                return Page();
            }

                //load existing appointments from database
            var existing = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == Appointment.Id);
            if (existing == null)
            {
                return NotFound();
            }

                // calculate service duration
            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == Appointment.ServiceId);
            if (service == null)
            {
                ModelState.AddModelError("Appointment.ServiceId", "Selected service was not found.");
                await LoadDropdownsAsync(Appointment.ServiceId, Appointment.ClientUserId);

                var user = await _userManager.FindByIdAsync(Appointment.ClientUserId);
                ClientEmailDisplay = user != null && !string.IsNullOrWhiteSpace(user.Email) ? user.Email : "(Unknown)";

                return Page();
            }

                // end time calculations
            var proposedStart = Appointment.StartDateTime;
            var proposedEnd = proposedStart.AddMinutes(service.DurationMinutes);

            if (proposedEnd <= proposedStart)
            {
                ModelState.AddModelError("Appointment.StartDateTime", "Invalid appointment time.");
                await LoadDropdownsAsync(Appointment.ServiceId, Appointment.ClientUserId);

                var user = await _userManager.FindByIdAsync(Appointment.ClientUserId);
                ClientEmailDisplay = user != null && !string.IsNullOrWhiteSpace(user.Email) ? user.Email : "(Unknown)";

                return Page();
            }

            // approval rules/criteria
            if (Appointment.Status == AppointmentStatus.Approved)
            {
                // cannot approve dates/times in the past
                if (proposedStart < DateTime.Now)
                {
                    ModelState.AddModelError("Appointment.Status", "You cannot approve an appointment in the past.");
                    await LoadDropdownsAsync(Appointment.ServiceId, Appointment.ClientUserId);

                    var user = await _userManager.FindByIdAsync(Appointment.ClientUserId);
                    ClientEmailDisplay = user != null && !string.IsNullOrWhiteSpace(user.Email) ? user.Email : "(Unknown)";

                    return Page();
                }
                
                // cannot approve overlapping appointments
                var overlapExists = await _context.Appointments.AnyAsync(a =>
                    a.Id != existing.Id &&
                    a.Status == AppointmentStatus.Approved &&
                    proposedStart < a.EndDateTime &&
                    proposedEnd > a.StartDateTime);

                if (overlapExists)
                {
                    ModelState.AddModelError("Appointment.Status", "This appointment overlaps an existing approved appointment.");
                    await LoadDropdownsAsync(Appointment.ServiceId, Appointment.ClientUserId);

                    var user = await _userManager.FindByIdAsync(Appointment.ClientUserId);
                    ClientEmailDisplay = user != null && !string.IsNullOrWhiteSpace(user.Email) ? user.Email : "(Unknown)";

                    return Page();
                }
            }

            // update fields
            existing.ClientUserId = Appointment.ClientUserId;
            existing.ServiceId = Appointment.ServiceId;
            existing.StartDateTime = proposedStart;
            existing.EndDateTime = proposedEnd;
            existing.Status = Appointment.Status;

            await _context.SaveChangesAsync();

            return RedirectToPage("./Index");
        }

        private async Task LoadDropdownsAsync(int selectedServiceId, string selectedClientUserId)
        {
            var services = await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            var clients = await _userManager.GetUsersInRoleAsync("Client");

            ServiceOptions = new SelectList(services, "Id", "Name", selectedServiceId);
            ClientOptions = new SelectList(clients, "Id", "Email", selectedClientUserId);
        }
    }
}