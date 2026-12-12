namespace VetKlinikSistemi.Models.DTOs;

public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlani, string KlinikAd, List<string> Hizmetler);

public record AsiGecmisiDto(int Id, string HayvanAdi, string AsiAdi, DateTime YapildigiTarih, DateTime? SonrakiDozTarihi, bool YaklasanMi);

public record HizmetCiroRaporDto(string HizmetAdi, int RandevuSayisi, decimal ToplamCiro);