using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.VeterinerSayisi =
                await _context.Veterinerler.CountAsync();

            ViewBag.HayvanSayisi =
                await _context.EvcilHayvanlar.CountAsync();

            ViewBag.HizmetSayisi =
                await _context.Hizmetler.CountAsync();

            ViewBag.RandevuSayisi =
                await _context.Randevular.CountAsync();

            return View();
        }
    }
}