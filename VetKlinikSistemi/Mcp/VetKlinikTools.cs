using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Mcp;

[McpServerToolType]
public class VetKlinikTools
{
    private readonly RandevuService _randevuService;
    private readonly EvcilHayvanService _hayvanService;
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetKlinikTools(
        RandevuService randevuService,
        EvcilHayvanService hayvanService,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? CurrentUserId =>
        _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih (YYYY-MM-DD) için boş olan veteriner hekim ve saatleri listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID numarası")] int hizmetId,
        [Description("Tarih (YYYY-MM-DD formatında, örn: 2026-12-15)")] string tarih)
    {
        if (!DateTime.TryParse(tarih, out var dt))
            return "Geçersiz tarih formatı. Örnek: 2026-12-15";

        var slotlar = await _randevuService.GetUygunSaatlerAsync(hizmetId, dt);
        if (slotlar.Count == 0)
            return $"{tarih} tarihinde bu hizmet için uygun saat bulunamadı.";

        return JsonSerializer.Serialize(slotlar);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi)
    {
        if (string.IsNullOrEmpty(CurrentUserId))
            return "Yetkisiz erişim: Kullanıcı doğrulanamadı.";

        var asilar = await _hayvanService.GetAsiTakvimiByHayvanAdiAsync(hayvanAdi, CurrentUserId, isAdminOrVet: false);
        if (asilar.Count == 0)
            return $"{hayvanAdi} adlı evcil hayvanınıza ait aşı kaydı bulunamadı.";

        var sonuc = asilar.Select(a => new
        {
            a.AsiAdi,
            YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
            SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd") ?? "Belirtilmemiş",
            a.Notlar
        });

        return JsonSerializer.Serialize(sonuc);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur; çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi,
        [Description("Veteriner ID numarası")] int veterinerId,
        [Description("Hizmet ID numarası")] int hizmetId,
        [Description("Randevu tarih ve saati (YYYY-MM-DD HH:mm formatında)")] string tarihSaat)
    {
        if (string.IsNullOrEmpty(CurrentUserId))
            return "Yetkisiz erişim: Kullanıcı doğrulanamadı.";

        if (!DateTime.TryParse(tarihSaat, out var dt))
            return "Geçersiz tarih/saat formatı. Örnek: 2026-12-15 10:30";

        var hayvan = await _context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.SahipId == CurrentUserId && h.Ad.ToLower() == hayvanAdi.ToLower());

        if (hayvan is null)
            return $"Size ait '{hayvanAdi}' adında bir evcil hayvan bulunamadı.";

        var (_, mesaj, randevu) = await _randevuService.RandevuOlusturAsync(
            CurrentUserId, hayvan.Id, veterinerId, hizmetId, dt);

        return randevu is null
            ? $"Randevu oluşturulamadı: {mesaj}"
            : $"{mesaj} (Randevu No: {randevu.Id}, Ücret: {randevu.Ucret} ₺)";
    }
}