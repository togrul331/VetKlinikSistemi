using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Models.Entities;

namespace VetKlinikSistemi.Services;

public class KlinikService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public KlinikService(ApplicationDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // --- KLİNİK ---
    public Task<List<Klinik>> GetKliniklerAsync() =>
        _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();

    public Task<Klinik?> GetKlinikByIdAsync(int id) =>
        _context.Klinikler.FindAsync(id).AsTask();

    public async Task CreateKlinikAsync(Klinik klinik)
    {
        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateKlinikAsync(Klinik klinik)
    {
        _context.Klinikler.Update(klinik);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteKlinikAsync(int id)
    {
        var k = await _context.Klinikler.FindAsync(id);
        if (k is not null)
        {
            _context.Klinikler.Remove(k);
            await _context.SaveChangesAsync();
        }
    }

    // --- HİZMET ---
    public Task<List<Hizmet>> GetHizmetlerAsync() =>
        _context.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();

    public Task<Hizmet?> GetHizmetByIdAsync(int id) =>
        _context.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == id);

    public async Task CreateHizmetAsync(Hizmet hizmet)
    {
        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateHizmetAsync(Hizmet hizmet)
    {
        _context.Hizmetler.Update(hizmet);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteHizmetAsync(int id)
    {
        var h = await _context.Hizmetler.FindAsync(id);
        if (h is not null)
        {
            _context.Hizmetler.Remove(h);
            await _context.SaveChangesAsync();
        }
    }

    // --- VETERİNER ---
    public Task<List<Veteriner>> GetVeterinerlerAsync() =>
        _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.AppUser)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

    public Task<Veteriner?> GetVeterinerByIdAsync(int id) =>
        _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<(bool Basarili, string? Hata)> CreateVeterinerAsync(
        string adSoyad, string email, string sifre, int klinikId, string uzmanlikAlani, List<int> hizmetIds)
    {
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            AdSoyad = adSoyad,
            EmailConfirmed = true
        };

        var userResult = await _userManager.CreateAsync(user, sifre);
        if (!userResult.Succeeded)
            return (false, string.Join(" ", userResult.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, "Veteriner");

        var vet = new Veteriner
        {
            AppUserId = user.Id,
            KlinikId = klinikId,
            AdSoyad = adSoyad,
            UzmanlikAlani = uzmanlikAlani
        };

        foreach (var hId in hizmetIds.Distinct())
            vet.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hId });

        _context.Veterinerler.Add(vet);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task DeleteVeterinerAsync(int id)
    {
        var vet = await _context.Veterinerler.FindAsync(id);
        if (vet is not null)
        {
            _context.Veterinerler.Remove(vet);
            await _context.SaveChangesAsync();
        }
    }

    // --- MÜSAİTLİK ---
    public async Task AddMusaitlikAsync(VeterinerMusaitlik musaitlik)
    {
        _context.VeterinerMusaitlikler.Add(musaitlik);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteMusaitlikAsync(int id)
    {
        var m = await _context.VeterinerMusaitlikler.FindAsync(id);
        if (m is not null)
        {
            _context.VeterinerMusaitlikler.Remove(m);
            await _context.SaveChangesAsync();
        }
    }
}