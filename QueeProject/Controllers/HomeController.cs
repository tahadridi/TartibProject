using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueeProject.Models.Entities;
using QueeProject.Data;

namespace QueeProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.WaitingCount = await _context.Tickets
                .CountAsync(t => t.Status == TicketStatus.Waiting
                              && t.CreatedAt.Date == DateTime.Today);

            ViewBag.OpenCounters = await _context.Counters
                .CountAsync(c => c.IsOpen);

            var completed = await _context.Tickets
                .Where(t => t.CreatedAt.Date == DateTime.Today
                         && t.Status == TicketStatus.Completed
                         && t.CalledAt != null)
                .ToListAsync();

            ViewBag.AvgWait = completed.Any()
                ? Math.Round(completed.Average(
                    t => (t.CalledAt!.Value - t.CreatedAt).TotalMinutes), 0)
                : 0;

            return View();
        }
    }
}