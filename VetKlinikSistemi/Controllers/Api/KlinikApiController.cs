using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Models.DTOs;
using VetKlinikSistemi.Models.Entities;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Controllers.Api;

[ApiController]
[Route("api")]
public class KlinikApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly KlinikService _klinikService;
    private readonly RandevuService _randevuService;

    public KlinikApiController(
        ApplicationDbContext context,
        KlinikService klinikService,
        RandevuService randevuService)
    {
        _context = context;
        _klinikService = klinikService;
        _randevuService = randevuService;
    }

    // 1. Tüm veteriner hekimleri (isteğe bağlı uzmanlık filtresiyle) listeleme
    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinerDto>>> GetVeterinerler([FromQuery] string? uzmanlik = null)
    {
        var veterinerler = await _klinikService.GetVeterinerlerAsync();

        var sonuc = veterinerler
            .Where(v => string.IsNullOrWhiteSpace(uzmanlik) ||
                        v.UzmanlikAlani.Contains(uzmanlik, StringComparison.OrdinalIgnoreCase))
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.UzmanlikAlani,
                v.Klinik?.Ad ?? "-",
                v.VeterinerHizmetler.Select(vh => vh.Hizmet?.Ad ?? "").ToList()
            ))
            .ToList();

        return Ok(sonuc);
    }

    // 2. Belirli bir tarihte, seçilen hizmet için uygun hekim ve saatleri getirme
    [HttpGet("uygun-hekimler")]
    public async Task<IActionResult> GetUygunHekimler([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        if (hizmetId <= 0)
            return BadRequest(new { hata = "Geçerli bir hizmetId giriniz." });

        var hizmet = await _klinikService.GetHizmetByIdAsync(hizmetId);
        if (hizmet is null)
            return NotFound(new { hata = "Hizmet bulunamadı." });

        var slotlar = await _randevuService.GetUygunSaatlerAsync(hizmetId, tarih);
        return Ok(slotlar);
    }

    // 3. Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları
    [HttpGet("asilar/{hayvanId:int}")]
    public async Task<ActionResult<List<AsiGecmisiDto>>> GetAsiGecmisi(int hayvanId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == hayvanId);

        if (hayvan is null)
            return NotFound(new { hata = "Evcil hayvan bulunamadı." });

        var bugun = DateTime.Today;
        var sonuc = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiGecmisiDto(
                a.Id,
                hayvan.Ad,
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun
            ))
            .ToList();

        return Ok(sonuc);
    }

    // 4. Hizmet türüne göre randevu sayısı ve ciro raporu (LINQ GroupBy)
    [HttpGet("rapor/ciro")]
    public async Task<ActionResult<List<HizmetCiroRaporDto>>> GetCiroRaporu()
    {
        var randevular = await _context.Randevular
            .Include(r => r.Hizmet)
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        var rapor = randevular
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetCiroRaporDto(
                g.Key,
                g.Count(),
                g.Sum(x => x.Ucret)
            ))
            .OrderByDescending(x => x.ToplamCiro)
            .ToList();

        return Ok(rapor);
    }
}