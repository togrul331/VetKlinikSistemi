using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VetKlinikSistemi.Models.Entities;

public class AppUser : IdentityUser
{
    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
    public Veteriner? VeterinerProfili { get; set; }
}