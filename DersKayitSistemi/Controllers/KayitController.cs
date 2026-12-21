using ClosedXML.Excel;
using DersKayitSistemi.Data;
using DersKayitSistemi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DersKayitSistemi.Controllers
{
    [Authorize]
    public class KayitController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private const int MaksimumAkts = 30;

        public KayitController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string OgrenciyiBelirle(string? ogrenciAdi)
        {
            if (User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(User.Identity?.Name))
            {
                return User.Identity!.Name!.Trim();
            }

            return string.IsNullOrWhiteSpace(ogrenciAdi) ? "ogrenci1" : ogrenciAdi.Trim();
        }

        public async Task<IActionResult> Index(string ogrenciAdi = "ogrenci1", string? arama = null, int? durumId = null, DateTime? baslangicTarihi = null, DateTime? bitisTarihi = null)
        {
            var aktifOgrenci = OgrenciyiBelirle(ogrenciAdi);

            var sorgu = _context.DersKayitlari
                .Include(k => k.Ders)
                    .ThenInclude(d => d!.DersTur)
                .Include(k => k.Durum)
                .Include(k => k.Belgeler)
                .Where(k => k.OgrenciAdi == aktifOgrenci)
                .AsQueryable();

            if (durumId.HasValue && durumId.Value > 0)
            {
                sorgu = sorgu.Where(k => k.DurumId == durumId.Value);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var aranan = arama.Trim().ToLower();
                sorgu = sorgu.Where(k => k.Ders != null && (k.Ders.DersAdi.ToLower().Contains(aranan) || (k.Ders.DersKodu != null && k.Ders.DersKodu.ToLower().Contains(aranan))));
            }

            if (baslangicTarihi.HasValue)
            {
                sorgu = sorgu.Where(k => k.KayitTarihi.Date >= baslangicTarihi.Value.Date);
            }

            if (bitisTarihi.HasValue)
            {
                sorgu = sorgu.Where(k => k.KayitTarihi.Date <= bitisTarihi.Value.Date);
            }

            var kayitlar = await sorgu
                .OrderByDescending(k => k.KayitTarihi)
                .ToListAsync();

            var tumOgrenciKayitlari = await _context.DersKayitlari
                .Include(k => k.Ders)
                .Where(k => k.OgrenciAdi == aktifOgrenci && k.Ders != null)
                .ToListAsync();

            ViewBag.OgrenciAdi = aktifOgrenci;
            ViewBag.ToplamAkts = tumOgrenciKayitlari.Sum(k => k.Ders!.Kredi ?? 0);
            ViewBag.Dersler = await _context.Dersler.Where(d => !d.SilindiMi).ToListAsync();
            ViewBag.Durumlar = await _context.Durumlar.ToListAsync();
            ViewBag.Arama = arama;
            ViewBag.SeciliDurumId = durumId;
            ViewBag.BaslangicTarihi = baslangicTarihi?.ToString("yyyy-MM-dd");
            ViewBag.BitisTarihi = bitisTarihi?.ToString("yyyy-MM-dd");

            return View(kayitlar);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(string ogrenciAdi, int dersId)
        {
            var aktifOgrenci = OgrenciyiBelirle(ogrenciAdi);

            var ders = await _context.Dersler.FirstOrDefaultAsync(d => d.Id == dersId && !d.SilindiMi);
            if (ders == null)
            {
                return NotFound();
            }

            bool zatenKayitli = await _context.DersKayitlari
                .AnyAsync(k => k.OgrenciAdi == aktifOgrenci && k.DersId == dersId);

            if (zatenKayitli)
            {
                TempData["Hata"] = "Bu derse zaten kayıtlısınız.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            int mevcutAkts = await _context.DersKayitlari
                .Where(k => k.OgrenciAdi == aktifOgrenci && k.Ders != null)
                .SumAsync(k => k.Ders!.Kredi ?? 0);

            int secilenKredi = ders.Kredi ?? 0;

            if (mevcutAkts + secilenKredi > MaksimumAkts)
            {
                TempData["Hata"] = $"30 AKTS sınırı aşıldı! Mevcut: {mevcutAkts}, Seçilen: {secilenKredi}";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            var ilkDurum = await _context.Durumlar.OrderBy(d => d.Id).FirstOrDefaultAsync();

            _context.DersKayitlari.Add(new DersKayit
            {
                OgrenciAdi = aktifOgrenci,
                DersId = dersId,
                DurumId = ilkDurum != null ? ilkDurum.Id : 1
            });
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Ders kaydı talebin oluşturuldu ve onaya gönderildi.";
            return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id, string ogrenciAdi = "ogrenci1")
        {
            var aktifOgrenci = OgrenciyiBelirle(ogrenciAdi);

            var kayit = await _context.DersKayitlari
                .Include(k => k.Ders)
                .Include(k => k.Durum)
                .FirstOrDefaultAsync(k => k.Id == id && k.OgrenciAdi == aktifOgrenci);

            if (kayit == null)
            {
                TempData["Hata"] = "Kayıtlı ders bulunamadı.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            if (kayit.Durum?.DurumAdi == "Onaylandı")
            {
                TempData["Hata"] = "Onaylanmış ders kaydı bırakılamaz.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            _context.DersKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{kayit.Ders?.DersAdi ?? "Ders"} kayıttan çıkarıldı.";
            return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BelgeYukle(int dersKayitId, IFormFile? dosya, string ogrenciAdi = "ogrenci1")
        {
            var aktifOgrenci = OgrenciyiBelirle(ogrenciAdi);

            var kayit = await _context.DersKayitlari
                .Include(k => k.Durum)
                .FirstOrDefaultAsync(k => k.Id == dersKayitId && k.OgrenciAdi == aktifOgrenci);

            if (kayit == null)
            {
                TempData["Hata"] = "Ders kaydı bulunamadı.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            if (kayit.Durum?.DurumAdi != "Onaylandı")
            {
                TempData["Hata"] = "Sadece 'Onaylandı' durumundaki kayıtlar için belge yüklenebilir.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            if (dosya == null || dosya.Length == 0)
            {
                TempData["Hata"] = "Lütfen yüklenecek bir dosya seçin.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            const long maxBoyut = 5 * 1024 * 1024;
            if (dosya.Length > maxBoyut)
            {
                TempData["Hata"] = "Dosya boyutu maksimum 5 MB olabilir.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            var izinliUzantilar = new[] { ".pdf", ".docx", ".xlsx", ".jpg", ".png" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!izinliUzantilar.Contains(uzanti))
            {
                TempData["Hata"] = "Sadece .pdf, .docx, .xlsx, .jpg ve .png uzantılı dosyalar yüklenebilir.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            var yuklemeKlasoru = Path.Combine(_env.WebRootPath, "Uploads", "Documents");
            if (!Directory.Exists(yuklemeKlasoru))
            {
                Directory.CreateDirectory(yuklemeKlasoru);
            }

            var benzersizDosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamDosyaYolu = Path.Combine(yuklemeKlasoru, benzersizDosyaAdi);

            using (var stream = new FileStream(tamDosyaYolu, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            var yeniBelge = new KayitBelge
            {
                DersKayitId = kayit.Id,
                OrijinalDosyaAdi = Path.GetFileName(dosya.FileName),
                KaydedilenDosyaAdi = benzersizDosyaAdi,
                DosyaYolu = $"/Uploads/Documents/{benzersizDosyaAdi}",
                YuklenmeTarihi = DateTime.Now,
                YukleyenKullanici = aktifOgrenci
            };

            _context.KayitBelgeleri.Add(yeniBelge);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"'{yeniBelge.OrijinalDosyaAdi}' belgesi başarıyla yüklendi.";
            return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BelgeGuncelle(int belgeId, IFormFile? dosya, string ogrenciAdi = "ogrenci1")
        {
            var aktifOgrenci = OgrenciyiBelirle(ogrenciAdi);

            var belge = await _context.KayitBelgeleri
                .Include(b => b.DersKayit)
                .FirstOrDefaultAsync(b => b.Id == belgeId && b.DersKayit != null && b.DersKayit.OgrenciAdi == aktifOgrenci);

            if (belge == null)
            {
                TempData["Hata"] = "Belge bulunamadı.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            if (dosya == null || dosya.Length == 0)
            {
                TempData["Hata"] = "Lütfen yüklenecek bir dosya seçin.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            const long maxBoyut = 5 * 1024 * 1024;
            if (dosya.Length > maxBoyut)
            {
                TempData["Hata"] = "Dosya boyutu maksimum 5 MB olabilir.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            var izinliUzantilar = new[] { ".pdf", ".docx", ".xlsx", ".jpg", ".png" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!izinliUzantilar.Contains(uzanti))
            {
                TempData["Hata"] = "Sadece .pdf, .docx, .xlsx, .jpg ve .png uzantılı dosyalar yüklenebilir.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            var yuklemeKlasoru = Path.Combine(_env.WebRootPath, "Uploads", "Documents");
            if (!Directory.Exists(yuklemeKlasoru))
            {
                Directory.CreateDirectory(yuklemeKlasoru);
            }

            var eskiDosyaYolu = Path.Combine(_env.WebRootPath, belge.DosyaYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(eskiDosyaYolu))
            {
                System.IO.File.Delete(eskiDosyaYolu);
            }

            var benzersizDosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamDosyaYolu = Path.Combine(yuklemeKlasoru, benzersizDosyaAdi);

            using (var stream = new FileStream(tamDosyaYolu, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            belge.OrijinalDosyaAdi = Path.GetFileName(dosya.FileName);
            belge.KaydedilenDosyaAdi = benzersizDosyaAdi;
            belge.DosyaYolu = $"/Uploads/Documents/{benzersizDosyaAdi}";
            belge.YuklenmeTarihi = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Basari"] = $"'{belge.OrijinalDosyaAdi}' belgesi başarıyla güncellendi.";
            return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BelgeSil(int belgeId, string ogrenciAdi = "ogrenci1")
        {
            var aktifOgrenci = OgrenciyiBelirle(ogrenciAdi);

            var belge = await _context.KayitBelgeleri
                .Include(b => b.DersKayit)
                .FirstOrDefaultAsync(b => b.Id == belgeId && b.DersKayit != null && b.DersKayit.OgrenciAdi == aktifOgrenci);

            if (belge == null)
            {
                TempData["Hata"] = "Belge bulunamadı.";
                return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
            }

            var eskiDosyaYolu = Path.Combine(_env.WebRootPath, belge.DosyaYolu.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(eskiDosyaYolu))
            {
                System.IO.File.Delete(eskiDosyaYolu);
            }

            _context.KayitBelgeleri.Remove(belge);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"'{belge.OrijinalDosyaAdi}' belgesi silindi.";
            return RedirectToAction(nameof(Index), new { ogrenciAdi = aktifOgrenci });
        }

        private async Task<List<DersKayit>> FiltreliKayitlariGetir(int? durumId, string? arama, DateTime? baslangicTarihi = null, DateTime? bitisTarihi = null)
        {
            var sorgu = _context.DersKayitlari
                .Include(k => k.Ders)
                .Include(k => k.Durum)
                .Include(k => k.Belgeler)
                .AsQueryable();

            if (durumId.HasValue && durumId.Value > 0)
            {
                sorgu = sorgu.Where(k => k.DurumId == durumId.Value);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var aranan = arama.Trim().ToLower();
                sorgu = sorgu.Where(k =>
                    k.OgrenciAdi.ToLower().Contains(aranan) ||
                    (k.Ders != null && k.Ders.DersAdi.ToLower().Contains(aranan)) ||
                    (k.Ders != null && k.Ders.DersKodu != null && k.Ders.DersKodu.ToLower().Contains(aranan)));
            }

            if (baslangicTarihi.HasValue)
            {
                sorgu = sorgu.Where(k => k.KayitTarihi.Date >= baslangicTarihi.Value.Date);
            }

            if (bitisTarihi.HasValue)
            {
                sorgu = sorgu.Where(k => k.KayitTarihi.Date <= bitisTarihi.Value.Date);
            }

            return await sorgu.OrderByDescending(k => k.KayitTarihi).ToListAsync();
        }

        [Authorize(Roles = "Ogretmen,Admin")]
        public async Task<IActionResult> Yonetim(int? durumId, string? arama, DateTime? baslangicTarihi, DateTime? bitisTarihi)
        {
            var tumKayitlar = await FiltreliKayitlariGetir(durumId, arama, baslangicTarihi, bitisTarihi);

            var durumlar = await _context.Durumlar.OrderBy(d => d.Id).ToListAsync();
            ViewBag.DurumListesi = new SelectList(durumlar, "Id", "DurumAdi", durumId);
            ViewBag.SeciliDurumId = durumId;
            ViewBag.Arama = arama;
            ViewBag.BaslangicTarihi = baslangicTarihi?.ToString("yyyy-MM-dd");
            ViewBag.BitisTarihi = bitisTarihi?.ToString("yyyy-MM-dd");

            return View(tumKayitlar);
        }

        [Authorize(Roles = "Ogretmen,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(int kayitId, int durumId, string? aciklama)
        {
            var kayit = await _context.DersKayitlari.FindAsync(kayitId);
            var durum = await _context.Durumlar.FindAsync(durumId);

            if (kayit == null || durum == null)
            {
                TempData["Hata"] = "Kayıt veya seçilen durum bulunamadı.";
                return RedirectToAction(nameof(Yonetim));
            }

            if (durum.DurumAdi == "Reddedildi" && string.IsNullOrWhiteSpace(aciklama))
            {
                TempData["Hata"] = "Başvuruyu reddederken açıklama yazmalısınız.";
                return RedirectToAction(nameof(Yonetim));
            }

            kayit.DurumId = durum.Id;
            kayit.Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"Kayıt durumu '{durum.DurumAdi}' olarak güncellendi.";
            return RedirectToAction(nameof(Yonetim));
        }

        [Authorize(Roles = "Ogretmen,Admin")]
        public async Task<IActionResult> ExcelIndir(int? durumId, string? arama, DateTime? baslangicTarihi, DateTime? bitisTarihi)
        {
            var kayitlar = await FiltreliKayitlariGetir(durumId, arama, baslangicTarihi, bitisTarihi);

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Ders Kayıtları");

            worksheet.Cell(1, 1).Value = "Üniversite Ders Kayıt ve Kredi Kotası Sistemi - Başvuru Raporu";
            worksheet.Range(1, 1, 1, 7).Merge().Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 13;

            worksheet.Cell(2, 1).Value = $"Rapor Tarihi: {DateTime.Now:dd.MM.yyyy HH:mm} | Toplam Kayıt: {kayitlar.Count}";
            worksheet.Range(2, 1, 2, 7).Merge().Style.Font.Italic = true;

            int baslikSatiri = 4;
            worksheet.Cell(baslikSatiri, 1).Value = "Öğrenci Adı";
            worksheet.Cell(baslikSatiri, 2).Value = "Ders Kodu";
            worksheet.Cell(baslikSatiri, 3).Value = "Ders Adı";
            worksheet.Cell(baslikSatiri, 4).Value = "AKTS";
            worksheet.Cell(baslikSatiri, 5).Value = "Başvuru Tarihi";
            worksheet.Cell(baslikSatiri, 6).Value = "Onay Durumu";
            worksheet.Cell(baslikSatiri, 7).Value = "Yüklenen Belge Sayısı";

            var baslikAraligi = worksheet.Range(baslikSatiri, 1, baslikSatiri, 7);
            baslikAraligi.Style.Font.Bold = true;
            baslikAraligi.Style.Fill.BackgroundColor = XLColor.DarkSlateBlue;
            baslikAraligi.Style.Font.FontColor = XLColor.White;

            int satir = 5;
            foreach (var k in kayitlar)
            {
                var durumAdi = k.Durum?.DurumAdi ?? "Beklemede";
                worksheet.Cell(satir, 1).Value = k.OgrenciAdi;
                worksheet.Cell(satir, 2).Value = k.Ders?.DersKodu ?? "-";
                worksheet.Cell(satir, 3).Value = k.Ders?.DersAdi ?? "-";
                worksheet.Cell(satir, 4).Value = k.Ders?.Kredi ?? 0;
                worksheet.Cell(satir, 5).Value = k.KayitTarihi.ToString("dd.MM.yyyy HH:mm");
                worksheet.Cell(satir, 6).Value = durumAdi;
                worksheet.Cell(satir, 7).Value = k.Belgeler?.Count ?? 0;

                if (durumAdi == "Onaylandı")
                {
                    worksheet.Cell(satir, 6).Style.Font.FontColor = XLColor.DarkGreen;
                    worksheet.Cell(satir, 6).Style.Font.Bold = true;
                }
                else if (durumAdi == "Reddedildi")
                {
                    worksheet.Cell(satir, 6).Style.Font.FontColor = XLColor.DarkRed;
                }

                satir++;
            }

            worksheet.Cell(satir, 3).Value = "GENEL TOPLAM:";
            worksheet.Cell(satir, 3).Style.Font.Bold = true;
            worksheet.Cell(satir, 4).Value = kayitlar.Sum(k => k.Ders?.Kredi ?? 0);
            worksheet.Cell(satir, 4).Style.Font.Bold = true;
            worksheet.Cell(satir, 6).Value = $"Onaylı: {kayitlar.Count(k => k.Durum?.DurumAdi == "Onaylandı")}";
            worksheet.Cell(satir, 6).Style.Font.Bold = true;
            worksheet.Cell(satir, 7).Value = kayitlar.Sum(k => k.Belgeler?.Count ?? 0);
            worksheet.Cell(satir, 7).Style.Font.Bold = true;
            worksheet.Range(satir, 1, satir, 7).Style.Fill.BackgroundColor = XLColor.LightGray;
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var icerik = stream.ToArray();

            string dosyaAdi = $"Kayit_Listesi_{DateTime.Now:yyyyMMdd}.xlsx";
            return File(icerik, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", dosyaAdi);
        }

        [Authorize(Roles = "Ogretmen,Admin")]
        public async Task<IActionResult> PdfIndir(int? durumId, string? arama, DateTime? baslangicTarihi, DateTime? bitisTarihi)
        {
            QuestPDF.Settings.License = LicenseType.Community;
            var kayitlar = await FiltreliKayitlariGetir(durumId, arama, baslangicTarihi, bitisTarihi);

            int toplamKayit = kayitlar.Count;
            int onayliSayisi = kayitlar.Count(k => k.Durum?.DurumAdi == "Onaylandı");
            int bekleyenSayisi = kayitlar.Count(k => k.Durum?.DurumAdi != "Onaylandı" && k.Durum?.DurumAdi != "Reddedildi");
            int toplamAkts = kayitlar.Sum(k => k.Ders?.Kredi ?? 0);

            var belge = Document.Create(container =>
            {
            container.Page(page =>
            {
            page.Size(PageSizes.A4);
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Column(headerCol =>
            {
                headerCol.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Üniversite Ders Kayıt ve Kredi Kotası Sistemi").Bold().FontSize(14).FontColor(Colors.Blue.Darken2);
                        col.Item().Text("Ders Kayıt Başvuruları ve Onay Durumu Raporu").FontSize(11).FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(150).AlignRight().Text($"Tarih: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9);
                });

                headerCol.Item().PaddingTop(8).Background(Colors.Grey.Lighten4).Padding(8).Row(ozetRow =>
                {
                    ozetRow.RelativeItem().Text($"Toplam Başvuru: {toplamKayit}").Bold();
                    ozetRow.RelativeItem().Text($"Onaylanan: {onayliSayisi}").Bold().FontColor(Colors.Green.Darken2);
                    ozetRow.RelativeItem().Text($"Bekleyen: {bekleyenSayisi}").Bold().FontColor(Colors.Orange.Darken2);
                    ozetRow.RelativeItem().Text($"Toplam AKTS: {toplamAkts}").Bold();
                });
            });

            page.Content().PaddingVertical(15).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn(1.2f);
                });

                table.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Öğrenci Adı").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Ders Adı").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("AKTS").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Başvuru Tarihi").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Onay Durumu").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Belge").Bold();
                });

                foreach (var k in kayitlar)
                {
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(k.OgrenciAdi);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(k.Ders?.DersAdi ?? "-");
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text($"{k.Ders?.Kredi ?? 0}");
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(k.KayitTarihi.ToString("dd.MM.yyyy"));
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(k.Durum?.DurumAdi ?? "Beklemede");
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text($"{k.Belgeler?.Count ?? 0} Adet");
                }
            });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Sayfa ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
            });

            byte[] pdfBytes = belge.GeneratePdf();
            string dosyaAdi = $"Kayit_Raporu_{DateTime.Now:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", dosyaAdi);
        }
    }
}
