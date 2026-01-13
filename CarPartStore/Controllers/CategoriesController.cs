using Microsoft.AspNetCore.Mvc;
using System.Linq;
using CarPartsStore.Data;

namespace CarPartsStore.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CategoriesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult GetCategories()
        {
            var categories = _context.Categories
                .Select(c => new
                {
                    c.Id,
                    c.NameAr,
                    c.NameEn,
                    c.ParentId,
                    c.Description
                })
                .ToList();

            return Ok(categories);
        }
    }
}