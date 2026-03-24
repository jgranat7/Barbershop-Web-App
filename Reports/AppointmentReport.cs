using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BarbershopWebApp.Data;
using BarbershopWebApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BarbershopWebApp.Reports
{
    public class AppointmentReportRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public AppointmentStatus? Status { get; set; }
        public string? ClientEmailContains { get; set; }
    }

    public class AppointmentReportRow
    {
        public string ClientEmail { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public AppointmentStatus Status { get; set; }
    }

    public class AppointmentReport : ReportBase<AppointmentReportRequest, AppointmentReportRow>
    {
        private readonly ApplicationDbContext _context;

        public AppointmentReport(ApplicationDbContext context)
        {
            _context = context;
            Title = "Appointment Report";
        }

        protected override async Task<List<AppointmentReportRow>> GenerateAsync(AppointmentReportRequest request)
        {
            var start = request.StartDate.Date;
            var endExclusive = request.EndDate.Date.AddDays(1);

            var query = _context.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.ClientUser)
                .Where(a => a.StartDateTime >= start && a.StartDateTime < endExclusive);

            if (request.Status.HasValue)
            {
                query = query.Where(a => a.Status == request.Status.Value);
            }

            if (!string.IsNullOrWhiteSpace(request.ClientEmailContains))
            {
                var term = request.ClientEmailContains.Trim();
                query = query.Where(a => a.ClientUser != null && a.ClientUser.Email != null && a.ClientUser.Email.Contains(term));
            }

            var rows = await query
                .OrderBy(a => a.StartDateTime)
                .Select(a => new AppointmentReportRow
                {
                    ClientEmail = a.ClientUser != null && a.ClientUser.Email != null ? a.ClientUser.Email : "(Unknown)",
                    ServiceName = a.Service != null ? a.Service.Name : "(Unknown)",
                    StartTime = a.StartDateTime,
                    EndTime = a.EndDateTime,
                    Status = a.Status
                })
                .ToListAsync();

            return rows;
        }
    }
}