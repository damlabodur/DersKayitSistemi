using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersKayitSistemi.Models
{
    public class Durum
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Durum adı zorunludur.")]
        [StringLength(50)]
        public string DurumAdi { get; set; } = string.Empty;

        [StringLength(40)]
        public string RenkSinifi { get; set; } = "bg-warning text-dark";
    }
}
