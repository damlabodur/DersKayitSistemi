using DersKayitSistemi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DersKayitSistemi.Controllers
{
    [Authorize(Roles = "Ogretmen,Admin")]
    public class RolYonetimController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RolYonetimController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kullanicilar = await _context.Kullanicilar
                .Include(k => k.Rol)
                .OrderBy(k => k.AdSoyad)
                .ToListAsync();

            var roller = await _context.Roller.OrderBy(r => r.Id).ToListAsync();
            ViewBag.Roller = new SelectList(roller, "Id", "RolAdi");

            return View(kullanicilar);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RolDegistir(int kullaniciId, int rolId)
        {
            var kullanici = await _context.Kullanicilar
                .Include(k => k.Rol)
                .FirstOrDefaultAsync(k => k.Id == kullaniciId);

            var yeniRol = await _context.Roller.FindAsync(rolId);

            if (kullanici == null || yeniRol == null)
            {
                TempData["Hata"] = "Kullanıcı veya seçilen rol bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            if (kullanici.Rol?.RolAdi == "Ogretmen" || kullanici.Rol?.RolAdi == "Admin")
            {
                TempData["Hata"] = "Öğretmen veya yönetici rolüne sahip kullanıcıların rolü değiştirilemez!";
                return RedirectToAction(nameof(Index));
            }

            kullanici.RolId = yeniRol.Id;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{kullanici.AdSoyad} adlı kullanıcının rolü '{yeniRol.RolAdi}' olarak güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}