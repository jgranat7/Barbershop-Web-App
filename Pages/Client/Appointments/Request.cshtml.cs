using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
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

namespace BarbershopWebApp.Pages.Client.Appointments
{
    [Authorize(Roles = "Client")]
    public class RequestModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public RequestModel(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public SelectList ServiceOptions { get; set; } = default!;
        public List<string> AvailableTimes { get; set; } = new();

        public class RequestInput
        {
            [Required(ErrorMessage = "Please select a service.")]
            public int? ServiceId { get; set; }

            [Required]
            public DateTime? SelectedDate { get; set; }

            public string SelectedTime { get; set; } = "";
        }

        [BindProperty]
        public RequestInput Input { get; set; } = new()
        {
            SelectedDate = DateTime.Today
        };

        public async Task OnGetAsync()
        {
            await LoadServicesAsync();
        }

        
        public async Task<IActionResult> OnPostAsync(string? action)
        {
            await LoadServicesAsync();

            // block date/times that have passed
            if (Input.SelectedDate != null && Input.SelectedDate.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("Input.SelectedDate", "You cannot select a past date.");
            }

            if (action == "LoadTimes")
            {
                // only valid date/times can be loaded (none in the past)
                if (Input.ServiceId == null)
                {
                    ModelState.AddModelError("Input.ServiceId", "Please select a service.");
                    return Page();
                }

                if (Input.SelectedDate == null)
                {
                    ModelState.AddModelError("Input.SelectedDate", "Please select a date.");
                    return Page();
                }

                if (!ModelState.IsValid)
                {
                    return Page();
                }

                AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate.Value.Date, Input.ServiceId.Value);
                return Page();
            }

            if (action == "SubmitRequest")
            {
                // validating all fields for submission
                if (Input.ServiceId == null)
                {
                    ModelState.AddModelError("Input.ServiceId", "Please select a service.");
                }

                if (Input.SelectedDate == null)
                {
                    ModelState.AddModelError("Input.SelectedDate", "Please select a date.");
                }

                if (string.IsNullOrWhiteSpace(Input.SelectedTime))
                {
                    ModelState.AddModelError("Input.SelectedTime", "Please select a time.");
                }

                if (!ModelState.IsValid)
                {
                    if (Input.SelectedDate != null && Input.ServiceId != null)
                    {
                        AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate.Value.Date, Input.ServiceId.Value);
                    }

                    TempData["Message"] = "Please fix the errors and try again.";
                    return Page();
                }

                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Challenge();
                }

                var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == Input.ServiceId.Value);
                if (service == null)
                {
                    ModelState.AddModelError("Input.ServiceId", "Selected service was not found.");
                    AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate!.Value.Date, Input.ServiceId!.Value);
                    TempData["Message"] = "Selected service was not found.";
                    return Page();
                }

                if (!DateTime.TryParse(Input.SelectedTime, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsedTime))
                {
                    ModelState.AddModelError("Input.SelectedTime", "Invalid time selected.");
                    AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate!.Value.Date, Input.ServiceId!.Value);
                    TempData["Message"] = "Invalid time selected.";
                    return Page();
                }

                var start = Input.SelectedDate!.Value.Date.AddHours(parsedTime.Hour).AddMinutes(parsedTime.Minute);
                var end = start.AddMinutes(service.DurationMinutes);

                // block scheduling in the past
                if (start < DateTime.Now)
                {
                    ModelState.AddModelError("Input.SelectedTime", "You cannot select a time in the past.");
                    AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate.Value.Date, Input.ServiceId.Value);
                    TempData["Message"] = "You cannot select a time in the past.";
                    return Page();
                }

                // block duplicate appointment time requests to avoid overlap
                var overlapExists = await _context.Appointments.AnyAsync(a =>
                    a.Status == AppointmentStatus.Approved &&
                    start < a.EndDateTime &&
                    end > a.StartDateTime);

                if (overlapExists)
                {
                    ModelState.AddModelError("Input.SelectedTime", "That time overlaps an existing appointment. Please pick another time.");
                    AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate.Value.Date, Input.ServiceId.Value);
                    return Page();
                }

                // Optional extra guard: prevent exact duplicate start requests for Pending/Approved
                var existsSameStart = await _context.Appointments.AnyAsync(a =>
                    a.StartDateTime == start &&
                    (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

                if (existsSameStart)
                {
                    ModelState.AddModelError("Input.SelectedTime", "That time was just taken. Please pick another time.");
                    AvailableTimes = await GetAvailableTimesAsync(Input.SelectedDate.Value.Date, Input.ServiceId.Value);
                    return Page();
                }

                var appointment = new Appointment
                {
                    ClientUserId = user.Id,
                    ServiceId = service.Id,
                    StartDateTime = start,
                    EndDateTime = end,
                    Status = AppointmentStatus.Pending
                };

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Appointment request submitted successfully.";
                return RedirectToPage("/Client/Index");
            }

            TempData["Message"] = "No action was performed. Please try again.";
            return Page();
        }

        private async Task<List<string>> GetAvailableTimesAsync(DateTime date, int serviceId)
        {
            // load service durations to check for overlap or conflict
            var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == serviceId);
            if (service == null)
            {
                return new List<string>();
            }

            var durationMinutes = service.DurationMinutes;

            // 9:00 - 5:00pm, 15 min increments
            var open = new TimeSpan(9, 0, 0);
            var close = new TimeSpan(17, 0, 0);

            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            // load approved appointments for the day (as ranges)
            var booked = await _context.Appointments
                .Where(a => a.Status == AppointmentStatus.Approved
                            && a.StartDateTime >= dayStart
                            && a.StartDateTime < dayEnd)
                .Select(a => new { a.StartDateTime, a.EndDateTime })
                .ToListAsync();

            // create start times in 15 min increments based on calculated logic above
            var times = new List<DateTime>();
            var cursor = dayStart.Add(open);
            var lastPossibleStart = dayStart.Add(close).AddMinutes(-durationMinutes);

            while (cursor <= lastPossibleStart)
            {
                times.Add(cursor);
                cursor = cursor.AddMinutes(15);
            }

            // if selected date is today, remove past time slots, rounding to nearest 15 min mark
            if (date.Date == DateTime.Today)
            {
                var now = DateTime.Now;
                var rounded = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);

                var minutesToAdd = 15 - (rounded.Minute % 15);
                if (minutesToAdd == 15) minutesToAdd = 0;

                var nextSlot = rounded.AddMinutes(minutesToAdd);

                times = times.Where(t => t >= nextSlot).ToList();
            }

            // filter out overlapped times
            var available = new List<string>();

            foreach (var t in times)
            {
                var candidateStart = t;
                var candidateEnd = t.AddMinutes(durationMinutes);

                var overlaps = booked.Any(b =>
                    candidateStart < b.EndDateTime &&
                    candidateEnd > b.StartDateTime);

                if (!overlaps)
                {
                    available.Add(candidateStart.ToString("h:mm tt"));
                }
            }

            return available;
        }

        private async Task LoadServicesAsync()
        {
            var services = await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            ServiceOptions = new SelectList(services, "Id", "Name");
        }
    }
}