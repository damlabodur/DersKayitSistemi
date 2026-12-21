using System.Collections.Generic;
namespace DersKayitSistemi.Models
{
    public class AnaSayfaOzetModel
    {
        public string KullaniciAdi { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;

        public int ToplamBasvuruSayisi { get; set; }
        public int OnaylananSayisi { get; set; }
        public int BekleyenSayisi { get; set; }
        public int ToplamBelgeSayisi { get; set; }

        public List<DersKayit> SonBasvurular { get; set; } = new List<DersKayit>();
    }
}
