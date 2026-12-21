using DersKayitSistemi.Data;
using DersKayitSistemi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DersKayitSistemi.Controllers
{
    [Authorize]
    public class DersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var dersler = await _context.Dersler
                .Where(x => !x.SilindiMi)
                .Include(d => d.DersTur)
                .Include(d => d.Donem)
                .ToListAsync();
            return View(dersler);
        }

        [Authorize(Roles = "Ogretmen")]
        public IActionResult Create()
        {
            ListeleriYukle();
            return View();
        }

        [Authorize(Roles = "Ogretmen")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Ders ders)
        {
            if (ModelState.IsValid)
            {
                _context.Dersler.Add(ders);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ListeleriYukle(ders.DersTurId, ders.DonemId);
            return View(ders);
        }

        [Authorize(Roles = "Ogretmen")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var ders = await _context.Dersler.FindAsync(id);
            if (ders == null) return NotFound();

            ListeleriYukle(ders.DersTurId, ders.DonemId);
            return View(ders);
        }

        [Authorize(Roles = "Ogretmen")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Ders ders)
        {
            if (id != ders.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Dersler.Update(ders);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ListeleriYukle(ders.DersTurId, ders.DonemId);
            return View(ders);
        }

        [Authorize(Roles = "Ogretmen")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var ders = await _context.Dersler
                .Include(d => d.DersTur)
                .Include(d => d.Donem)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (ders == null) return NotFound();

            return View(ders);
        }

        [Authorize(Roles = "Ogretmen")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ders = await _context.Dersler.FindAsync(id);
            if (ders != null)
            {
                ders.SilindiMi = true;
                _context.Update(ders);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private void ListeleriYukle(object? seciliTurId = null, object? seciliDonemId = null)
        {
            ViewBag.DersTurId = new SelectList(_context.DersTurleri.ToList(), "Id", "TurAdi", seciliTurId);
            ViewBag.DonemId = new SelectList(_context.Donemler.ToList(), "Id", "DonemAdi", seciliDonemId);
        }
    }
}