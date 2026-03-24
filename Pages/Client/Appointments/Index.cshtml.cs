using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BarbershopWebApp.Data;
using BarbershopWebApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BarbershopWebApp.Pages.Client.Appointments
{
    [Authorize(Roles = "Client")]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public IndexModel(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public class AppointmentRow
        {
            public int Id { get; set; }
            public string ServiceName { get; set; } = "";
            public DateTime StartDateTime { get; set; }
            public DateTime EndDateTime { get; set; }
            public AppointmentStatus Status { get; set; }
        }

        public List<AppointmentRow> Appointments { get; set; } = new();

        public async Task OnGetAsync()
        {
            await LoadAppointmentsAsync();
        }

        public async Task<IActionResult> OnPostCancelAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge();
            }

            var appt = await _context.Appointments.FirstOrDefaultAsync(a => a.Id == id && a.ClientUserId == user.Id);
            if (appt == null)
            {
                TempData["Message"] = "Appointment not found.";
                return RedirectToPage();
            }

            if (appt.Status != AppointmentStatus.Pending)
            {
                TempData["Message"] = "Only pending appointments can be cancelled.";
                return RedirectToPage();
            }

            appt.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["Message"] = "Appointment cancelled.";
            return RedirectToPage();
        }

        private async Task LoadAppointmentsAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                Appointments = new List<AppointmentRow>();
                return;
            }

            var now = DateTime.Now;

            // filtered to sort by most recent appointments first
            Appointments = await _context.Appointments
                .Where(a => a.ClientUserId == user.Id)
                .Include(a => a.Service)
                .OrderBy(a => a.StartDateTime < now)
                .ThenBy(a => a.StartDateTime)
                .Select(a => new AppointmentRow
                {
                    Id = a.Id,
                    ServiceName = a.Service != null ? a.Service.Name : "(Unknown)",
                    StartDateTime = a.StartDateTime,
                    EndDateTime = a.EndDateTime,
                    Status = a.Status
                })
                .ToListAsync();
        }
    }
}