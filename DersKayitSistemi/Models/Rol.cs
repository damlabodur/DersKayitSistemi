using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DersKayitSistemi.Models
{
    [Table("Roller")]
    public class Rol
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string RolAdi { get; set; } = string.Empty;

        public ICollection<Kullanici> Kullanicilar { get; set; } = new List<Kullanici>();
    }
}
