using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BarbershopWebApp.Data;
using BarbershopWebApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BarbershopWebApp.Pages.Barber.Appointments
{
    [Authorize(Roles = "Barber")]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Appointment> Appointment { get; set; } = default!;

        public async Task OnGetAsync()
        {
            var now = DateTime.Now;

            // sort with upcoming appointments at the top
            Appointment = await _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.ClientUser) // <-- ADD THIS
                .OrderBy(a => a.StartDateTime < now)
                .ThenBy(a => a.StartDateTime)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostApproveAsync(int id)
        {
            var appt = await _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.ClientUser) // <-- ADD THIS (optional for approve, but consistent)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appt == null)
            {
                TempData["Message"] = "Appointment not found.";
                return RedirectToPage();
            }

            if (appt.Status != AppointmentStatus.Pending)
            {
                TempData["Message"] = "Only pending appointments can be approved.";
                return RedirectToPage();
            }

            if (appt.Service == null)
            {
                TempData["Message"] = "Service was not found for this appointment.";
                return RedirectToPage();
            }

            var proposedStart = appt.StartDateTime;
            var proposedEnd = proposedStart.AddMinutes(appt.Service.DurationMinutes);

            // cannot approve appoints set in the past
            if (proposedStart < DateTime.Now)
            {
                TempData["Message"] = "You cannot approve an appointment in the past.";
                return RedirectToPage();
            }

            // cannot overlap an already approved appointment
            var overlapExists = await _context.Appointments.AnyAsync(a =>
                a.Id != appt.Id &&
                a.Status == AppointmentStatus.Approved &&
                proposedStart < a.EndDateTime &&
                proposedEnd > a.StartDateTime);

            if (overlapExists)
            {
                TempData["Message"] = "Cannot approve: this appointment overlaps an existing approved appointment.";
                return RedirectToPage();
            }

            appt.EndDateTime = proposedEnd;
            appt.Status = AppointmentStatus.Approved;

            await _context.SaveChangesAsync();

            TempData["Message"] = "Appointment approved.";
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDenyAsync(int id)
        {
            var appt = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appt == null)
            {
                TempData["Message"] = "Appointment not found.";
                return RedirectToPage();
            }

            if (appt.Status != AppointmentStatus.Pending)
            {
                TempData["Message"] = "Only pending appointments can be denied.";
                return RedirectToPage();
            }

            appt.Status = AppointmentStatus.Denied;
            await _context.SaveChangesAsync();

            TempData["Message"] = "Appointment denied.";
            return RedirectToPage();
        }
    }
}