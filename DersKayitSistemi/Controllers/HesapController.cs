using DersKayitSistemi.Data;
using DersKayitSistemi.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DersKayitSistemi.Controllers
{
    public class HesapController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<Kullanici> _sifreSifreleme = new PasswordHasher<Kullanici>();

        public HesapController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Giris(string? donusUrl = null)
        {
            ViewBag.DonusUrl = donusUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(string kullaniciAdi, string sifre, string? donusUrl = null)
        {
            kullaniciAdi = kullaniciAdi?.Trim() ?? string.Empty;
            sifre = sifre?.Trim() ?? string.Empty;

            var kullanici = await _context.Kullanicilar
                .Include(k => k.Rol)
                .FirstOrDefaultAsync(k => k.KullaniciAdi == kullaniciAdi);

            if (kullanici != null)
            {
                bool sifreDogruMu = false;

                try
                {
                    var sonuc = _sifreSifreleme.VerifyHashedPassword(kullanici, kullanici.Sifre, sifre);
                    sifreDogruMu = (sonuc != PasswordVerificationResult.Failed);
                }
                catch (FormatException)
                {
                    sifreDogruMu = (kullanici.Sifre == sifre);
                }

                if (sifreDogruMu)
                {
                    var rolAdi = kullanici.Rol?.RolAdi ?? "Ogrenci";

                    var talepler = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, kullanici.KullaniciAdi),
                        new Claim("AdSoyad", kullanici.AdSoyad),
                        new Claim(ClaimTypes.Role, rolAdi)
                    };
                    var kimlik = new ClaimsIdentity(talepler, CookieAuthenticationDefaults.AuthenticationScheme);

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(kimlik));
                    if (!string.IsNullOrEmpty(donusUrl) && Url.IsLocalUrl(donusUrl))
                    {
                        return Redirect(donusUrl);
                    }
                    if (rolAdi == "Ogretmen" || rolAdi == "Admin")
                    {
                        return RedirectToAction("Yonetim", "Kayit");
                    }

                    return RedirectToAction("Index", "Kayit");
                }
            }

            ViewBag.DonusUrl = donusUrl;
            ViewBag.Hata = "E-posta/Kullanıcı adı veya şifre hatalı.";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Giris", "Hesap");
        }

        [HttpGet]
        public IActionResult ErisimEngellendi(string? donusUrl = null)
        {
            ViewBag.DonusUrl = donusUrl;
            return View();
        }

        [HttpGet]
        public IActionResult Kaydol()
        {
            return View(new KaydolModeli());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kaydol(KaydolModeli model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.AdSoyad = model.AdSoyad.Trim();
            model.KullaniciAdi = model.KullaniciAdi.Trim();

            var kullaniciVarMi = await _context.Kullanicilar
                .AnyAsync(k => k.KullaniciAdi == model.KullaniciAdi);

            if (kullaniciVarMi)
            {
                ModelState.AddModelError("KullaniciAdi", "Bu e-posta / kullanıcı adı zaten kayıtlı.");
                return View(model);
            }

            var ogrenciRol = await _context.Roller
                .FirstOrDefaultAsync(r => r.RolAdi == "Ogrenci");

            if (ogrenciRol == null)
            {
                ogrenciRol = new Rol { RolAdi = "Ogrenci" };
                _context.Roller.Add(ogrenciRol);
                await _context.SaveChangesAsync();
            }

            var yeniKullanici = new Kullanici
            {
                AdSoyad = model.AdSoyad,
                KullaniciAdi = model.KullaniciAdi,
                RolId = ogrenciRol.Id
            };

           
            yeniKullanici.Sifre = _sifreSifreleme.HashPassword(yeniKullanici, model.Sifre);

            _context.Kullanicilar.Add(yeniKullanici);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Kayıt işlemi başarılı! Şimdi giriş yapabilirsiniz.";
            return RedirectToAction(nameof(Giris));
        }
    }
}