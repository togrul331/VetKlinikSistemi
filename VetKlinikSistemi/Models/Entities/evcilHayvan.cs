using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinikSistemi.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;
    public AppUser? Sahip { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(60)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40)]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(60)]
    public string Irk { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime DogumTarihi { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    [Range(0.1, 200, ErrorMessage = "Geçerli bir kilo giriniz.")]
    public decimal Kilo { get; set; }

    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string AsiAdi { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }
}

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public DateTime RandevuTarihi { get; set; }
    public int SureDakika { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturulmaTarihi { get; set; } = DateTime.UtcNow;
}