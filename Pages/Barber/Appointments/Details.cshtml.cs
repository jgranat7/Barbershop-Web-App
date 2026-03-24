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
    public class DetailsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public DetailsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public Appointment Appointment { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Service)
                .Include(a => a.ClientUser)
                .FirstOrDefaultAsync(a => a.Id == id.Value);

            if (appointment == null)
            {
                return NotFound();
            }

            Appointment = appointment;
            return Page();
        }
    }
}