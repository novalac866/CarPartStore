using CarPartsStore.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarPartStore.Controllers
{
    public class OffersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OffersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Offers
        public async Task<IActionResult> Index()
        {
            // فقط العروض النشطة
            var offers = await _context.Offers
                .Include(o => o.Product)
                .Where(o => o.ExpireAt > DateTime.Now)
                .OrderByDescending(o => o.AddedAt)
                .ToListAsync();

            return View(offers);
        }

        // GET: /Offers/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var offer = await _context.Offers
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (offer == null)
                return NotFound();

            return View(offer);
        }
    }
}
