using System.ComponentModel.DataAnnotations;

namespace VetKlinikSistemi.Models.ViewModels;

public class VeterinerCreateViewModel
{
    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3)]
    [DataType(DataType.Password)]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    public List<int> SeciliHizmetIds { get; set; } = new();
}