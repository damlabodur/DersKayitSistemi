using DersKayitSistemi.Data;
using DersKayitSistemi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DersKayitSistemi.Controllers
{
    [Authorize]
    public class AnaSayfaController : Controller
    {
        private readonly ApplicationDbContext _context; 

        public AnaSayfaController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var kullaniciAdi = User.Identity?.Name ?? "";
            var ogretmenMi = User.IsInRole("Ogretmen") || User.IsInRole("Admin");

            var sorgu = _context.DersKayitlari
                .Include(k => k.Ders)
                .Include(k => k.Durum)
                .AsQueryable();

            if (!ogretmenMi)
            {
                sorgu = sorgu.Where(k => k.OgrenciAdi == kullaniciAdi);
            }

            var kayitListesi = await sorgu.ToListAsync();

            var model = new AnaSayfaOzetModel
            {
                KullaniciAdi = kullaniciAdi,
                Rol = ogretmenMi ? "Öğretmen / Yönetici" : "Öğrenci",
                ToplamBasvuruSayisi = kayitListesi.Count,
                OnaylananSayisi = kayitListesi.Count(k => k.Durum != null && k.Durum.DurumAdi == "Onaylandı"),
                BekleyenSayisi = kayitListesi.Count(k => k.Durum != null && (k.Durum.DurumAdi == "Bekliyor" || k.Durum.DurumAdi == "Beklemede")),
                ToplamBelgeSayisi = ogretmenMi
                    ? await _context.KayitBelgeleri.CountAsync()
                    : await _context.KayitBelgeleri.CountAsync(b => b.DersKayit != null && b.DersKayit.OgrenciAdi == kullaniciAdi),
                SonBasvurular = kayitListesi
                    .OrderByDescending(k => k.KayitTarihi)
                    .Take(5)
                    .ToList()
            };

            return View(model);
        }
    }
}