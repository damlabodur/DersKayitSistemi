using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
namespace DersKayitSistemi.Models
{
    [Table("DersTurleri")]
    public class DersTur
    {
        [Key]
        public int Id { get; set; }
        public string TurAdi { get; set; } = string.Empty;
    }
}
