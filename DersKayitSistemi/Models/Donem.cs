using System.ComponentModel.DataAnnotations.Schema;
namespace DersKayitSistemi.Models
{
    [Table("Donemler")]
    public class Donem
    {
        public int Id { get; set; }
        public string DonemAdi { get; set; } = string.Empty;
    }
}
