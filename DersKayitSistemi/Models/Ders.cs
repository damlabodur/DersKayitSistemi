using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace DersKayitSistemi.Models
{
    public class Ders
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage = "Ders kodu zorunludur.")]
        public string DersKodu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ders adı zorunludur.")]
        public string DersAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kredi zorunludur.")]
        [Range(1, 30, ErrorMessage = "Kredi 1 ile 30 arasında olmalıdır.")]
        public int? Kredi { get; set; }

        [Required(ErrorMessage = "Kontenjan zorunludur.")]
        [Range(1, 500, ErrorMessage = "Kontenjan 1 ile 500 arasında olmalıdır.")]
        public int? Kontenjan { get; set; }

        [Column("DersTurId")]
        public int? DersTurId { get; set; }
        public DersTur? DersTur { get; set; }
        [Column("DonemId")]
        public int? DonemId { get; set; }
        public Donem? Donem { get; set; }
        public bool SilindiMi { get; set; } = false;
    }
}
