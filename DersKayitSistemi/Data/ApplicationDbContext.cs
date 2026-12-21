using DersKayitSistemi.Models;
using Microsoft.EntityFrameworkCore;

namespace DersKayitSistemi.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }
        public DbSet<Ders> Dersler { get; set; }
        public DbSet<DersTur> DersTurleri { get; set; }
        public DbSet<Donem> Donemler { get; set; }
        public DbSet<DersKayit> DersKayitlari { get; set; }
        public DbSet<Rol> Roller { get; set; }
        public DbSet<Kullanici> Kullanicilar { get; set; }
        public DbSet<Durum> Durumlar { get; set; }
        public DbSet<KayitBelge> KayitBelgeleri { get; set; }
    }
}
