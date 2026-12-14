using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Models.Entities;

namespace VetKlinikSistemi.Services;

public class UygunSlotDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAd { get; set; } = string.Empty;
    public string Uzmanlik { get; set; } = string.Empty;
    public string Saat { get; set; } = string.Empty;
}

public class RandevuService
{
    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<UygunSlotDto>> GetUygunSaatlerAsync(int hizmetId, DateTime tarih)
    {
        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null) return new List<UygunSlotDto>();

        var gun = tarih.DayOfWeek;
        var gunBaslangic = tarih.Date;
        var gunBitis = gunBaslangic.AddDays(1);

        var veterinerler = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId)
                     && v.Musaitlikler.Any(m => m.Gun == gun))
            .ToListAsync();

        var mevcutRandevular = await _context.Randevular
            .Where(r => r.RandevuTarihi >= gunBaslangic && r.RandevuTarihi < gunBitis
                     && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .ToListAsync();

        var sonuc = new List<UygunSlotDto>();

        foreach (var vet in veterinerler)
        {
            var vetRandevulari = mevcutRandevular.Where(r => r.VeterinerId == vet.Id).ToList();

            foreach (var m in vet.Musaitlikler.Where(x => x.Gun == gun))
            {
                var slot = m.BaslangicSaati;
                while (slot + TimeSpan.FromMinutes(hizmet.SureDakika) <= m.BitisSaati)
                {
                    var slotBas = gunBaslangic.Add(slot);
                    var slotBit = slotBas.AddMinutes(hizmet.SureDakika);

                    bool cakisiyor = vetRandevulari.Any(r =>
                    {
                        var rBas = r.RandevuTarihi;
                        var rBit = r.RandevuTarihi.AddMinutes(r.SureDakika);
                        return slotBas < rBit && slotBit > rBas;
                    });

                    bool klinikAcikMi = hizmet.Klinik is null ||
                        (slot >= hizmet.Klinik.AcilisSaati &&
                         slot + TimeSpan.FromMinutes(hizmet.SureDakika) <= hizmet.Klinik.KapanisSaati);

                    if (!cakisiyor && klinikAcikMi && slotBas > DateTime.Now)
                    {
                        sonuc.Add(new UygunSlotDto
                        {
                            VeterinerId = vet.Id,
                            VeterinerAd = vet.AdSoyad,
                            Uzmanlik = vet.UzmanlikAlani,
                            Saat = slot.ToString(@"hh\:mm")
                        });
                    }

                    slot = slot.Add(TimeSpan.FromMinutes(30));
                }
            }
        }

        return sonuc.OrderBy(s => s.Saat).ThenBy(s => s.VeterinerAd).ToList();
    }

    public async Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
        string userId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuTarihi)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == userId);
        if (hayvan is null)
            return (false, "Seçilen evcil hayvan size ait değil veya bulunamadı.", null);

        var hizmet = await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null)
            return (false, "Hizmet bulunamadı.", null);

        var talepSaati = randevuTarihi.TimeOfDay;
        var talepBitis = talepSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));
        if (hizmet.Klinik is not null && (talepSaati < hizmet.Klinik.AcilisSaati || talepBitis > hizmet.Klinik.KapanisSaati))
            return (false, $"Seçilen saat kliniğin çalışma saatleri ({hizmet.Klinik.AcilisSaati:hh\\:mm} - {hizmet.Klinik.KapanisSaati:hh\\:mm}) dışındadır.", null);

        var vet = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (vet is null)
            return (false, "Veteriner hekim bulunamadı.", null);

        if (!vet.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            return (false, $"{vet.AdSoyad} bu hizmeti vermemektedir.", null);

        if (randevuTarihi <= DateTime.Now)
            return (false, "Geçmiş bir tarih/saat için randevu alınamaz.", null);

        var saat = randevuTarihi.TimeOfDay;
        var bitisSaati = saat.Add(TimeSpan.FromMinutes(hizmet.SureDakika));
        bool musaitMi = vet.Musaitlikler.Any(m =>
            m.Gun == randevuTarihi.DayOfWeek && m.BaslangicSaati <= saat && bitisSaati <= m.BitisSaati);

        if (!musaitMi)
            return (false, $"{vet.AdSoyad} seçilen gün ve saatte ({saat:hh\\:mm} - {bitisSaati:hh\\:mm}) müsait değil.", null);

        var yeniBas = randevuTarihi;
        var yeniBit = randevuTarihi.AddMinutes(hizmet.SureDakika);

        var gunRandevulari = await _context.Randevular
            .Where(r => r.VeterinerId == veterinerId
                     && r.RandevuTarihi.Date == randevuTarihi.Date
                     && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .ToListAsync();

        var cakisan = gunRandevulari.FirstOrDefault(r =>
            yeniBas < r.RandevuTarihi.AddMinutes(r.SureDakika) && yeniBit > r.RandevuTarihi);

        if (cakisan is not null)
            return (false, $"Seçilen saat {cakisan.RandevuTarihi:HH:mm} - {cakisan.RandevuTarihi.AddMinutes(cakisan.SureDakika):HH:mm} randevusuyla çakışıyor.", null);

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            RandevuTarihi = randevuTarihi,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();
        return (true, "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.", randevu);
    }

    public Task<List<Randevu>> GetKullaniciRandevulariAsync(string userId) =>
        _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.EvcilHayvan!.SahipId == userId)
            .OrderByDescending(r => r.RandevuTarihi)
            .ToListAsync();

    public Task<List<Randevu>> GetVeterinerRandevulariAsync(string vetAppUserId) =>
        _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Where(r => r.Veteriner!.AppUserId == vetAppUserId)
            .OrderByDescending(r => r.RandevuTarihi)
            .ToListAsync();

    public Task<List<Randevu>> GetTumRandevularAsync() =>
        _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.RandevuTarihi)
            .ToListAsync();

    public async Task<Randevu?> GetRandevuDetayAsync(int id, string userId, bool isAdmin, bool isVet)
    {
        var r = await _context.Randevular
            .Include(x => x.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(x => x.Veteriner)
            .Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (r is null) return null;
        if (isAdmin) return r;
        if (isVet && r.Veteriner?.AppUserId == userId) return r;
        if (r.EvcilHayvan?.SahipId == userId) return r;

        return null;
    }

    public async Task<bool> DurumGuncelleAsync(int id, RandevuDurumu durum, string? muayeneNotu, string userId, bool isAdmin)
    {
        var r = await _context.Randevular.Include(x => x.Veteriner).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return false;
        if (!isAdmin && r.Veteriner?.AppUserId != userId) return false;

        r.Durum = durum;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
            r.MuayeneNotu = muayeneNotu;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IptalEtAsync(int id, string userId, bool isAdmin)
    {
        var r = await _context.Randevular.Include(x => x.EvcilHayvan).FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return false;
        if (!isAdmin && r.EvcilHayvan?.SahipId != userId) return false;

        r.Durum = RandevuDurumu.IptalEdildi;
        await _context.SaveChangesAsync();
        return true;
    }
}