using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinikSistemi.Models.Entities;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Phone]
    [StringLength(20)]
    public string? Telefon { get; set; }

    public TimeSpan AcilisSaati { get; set; } = new(09, 0, 0);
    public TimeSpan KapanisSaati { get; set; } = new(18, 0, 0);

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}

public class Hizmet
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Aciklama { get; set; }

    [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
    public decimal Ucret { get; set; }

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
}