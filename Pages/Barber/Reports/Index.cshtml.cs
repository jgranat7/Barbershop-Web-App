using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using BarbershopWebApp.Data;
using BarbershopWebApp.Models;
using BarbershopWebApp.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BarbershopWebApp.Pages.Barber.Reports
{
    [Authorize(Roles = "Barber")]
    public class IndexModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public IndexModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public class InputModel
        {
            [Required]
            [DataType(DataType.Date)]
            public DateTime StartDate { get; set; }

            [Required]
            [DataType(DataType.Date)]
            public DateTime EndDate { get; set; }

            public AppointmentStatus? Status { get; set; }

            public string? ClientEmailContains { get; set; }
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel
        {
            StartDate = DateTime.Today,
            EndDate = DateTime.Today
        };

        public string ReportTitle { get; set; } = "";
        public DateTime ReportGeneratedAt { get; set; }
        public List<AppointmentReportRow> Rows { get; set; } = new();

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostGenerateAsync()
        {
            if (Input.EndDate.Date < Input.StartDate.Date)
            {
                ModelState.AddModelError("Input.EndDate", "End Date must be the same as or after Start Date.");
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            ReportBase<AppointmentReportRequest, AppointmentReportRow> report = new AppointmentReport(_context);

            var request = new AppointmentReportRequest
            {
                StartDate = Input.StartDate,
                EndDate = Input.EndDate,
                Status = Input.Status,
                ClientEmailContains = Input.ClientEmailContains
            };

            Rows = await report.RunAsync(request);
            ReportTitle = report.Title;
            ReportGeneratedAt = report.GeneratedAt;

            return Page();
        }
    }
}