using System.Diagnostics;
using EasyUpdate.Data;          
using EasyUpdate.Data.Entities;
using EasyUpdate.Models;
using EasyUpdate.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EasyUpdate.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // The page is public, but update data is only for signed-in users
            if (User.Identity?.IsAuthenticated != true)
                return View();

            var updates = _context.ScheduledUpdates.AsNoTracking().Include(u => u.SoftwareApp);

            var model = new OverviewViewModel
            {
                HasApps = await _context.SoftwareApps.AnyAsync(),
                Active = await updates
                    .Where(u => u.Status == UpdateStatus.Pending || u.Status == UpdateStatus.Running)
                    .OrderByDescending(u => u.Status == UpdateStatus.Running)
                    .ThenBy(u => u.ScheduledStart)
                    .Take(6)
                    .ToListAsync(),
                Recent = await updates
                    .Where(u => u.Status != UpdateStatus.Pending && u.Status != UpdateStatus.Running)
                    .OrderByDescending(u => u.CompletedAt ?? u.ScheduledStart)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        [Authorize]
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
