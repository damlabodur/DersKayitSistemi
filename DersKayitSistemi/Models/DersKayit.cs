using System.ComponentModel.DataAnnotations.Schema;

namespace DersKayitSistemi.Models
{
    [Table("DersKayitlari")]
    public class DersKayit
    {
        public int Id { get; set; }
        public string OgrenciAdi { get; set; } = string.Empty;
        public int DersId { get; set; }
        public Ders? Ders { get; set; }
        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        public int DurumId { get; set; } = 1;
        public Durum? Durum { get; set; }
        public string? Aciklama { get; set; }
        public ICollection<KayitBelge>? Belgeler { get; set; } = new List<KayitBelge>();
        public bool SilindiMi { get; set; } = false;

    }
}
