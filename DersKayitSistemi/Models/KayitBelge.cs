using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersKayitSistemi.Models
{
    [Table("KayitBelgeleri")]
    public class KayitBelge
    {
        public int Id { get; set; }

        public int DersKayitId { get; set; }

        [ForeignKey("DersKayitId")]
        public DersKayit? DersKayit { get; set; }

        [Required]
        public string OrijinalDosyaAdi { get; set; } = string.Empty;

        [Required]
        public string KaydedilenDosyaAdi { get; set; } = string.Empty;

        [Required]
        public string DosyaYolu { get; set; } = string.Empty;

        public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;

        [Required]
        public string YukleyenKullanici { get; set; } = string.Empty;
    }
}