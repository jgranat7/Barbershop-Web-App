using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using BarbershopWebApp.Data;
using BarbershopWebApp.Models;

namespace BarbershopWebApp.Pages.Barber.Services
{
    public class IndexModel : PageModel
    {
        private readonly BarbershopWebApp.Data.ApplicationDbContext _context;

        public IndexModel(BarbershopWebApp.Data.ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Service> Service { get;set; } = default!;

        public async Task OnGetAsync()
        {
            Service = await _context.Services.ToListAsync();
        }
    }
}