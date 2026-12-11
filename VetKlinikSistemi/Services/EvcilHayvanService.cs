using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Data;
using VetKlinikSistemi.Models.Entities;

namespace VetKlinikSistemi.Services;

public class EvcilHayvanService
{
    private readonly ApplicationDbContext _context;

    public EvcilHayvanService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<List<EvcilHayvan>> GetKullaniciHayvanlariAsync(string sahipId) =>
        _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .ToListAsync();

    public async Task<EvcilHayvan?> GetHayvanDetayAsync(int id, string userId, bool isAdminOrVet)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan is null) return null;
        if (!isAdminOrVet && hayvan.SahipId != userId) return null;

        return hayvan;
    }

    public async Task CreateHayvanAsync(EvcilHayvan hayvan)
    {
        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateHayvanAsync(EvcilHayvan hayvan)
    {
        _context.EvcilHayvanlar.Update(hayvan);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteHayvanAsync(int id, string userId, bool isAdmin)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null) return false;
        if (!isAdmin && hayvan.SahipId != userId) return false;

        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<AsiKaydi>> GetAsiTakvimiByHayvanAdiAsync(string hayvanAdi, string? userId, bool isAdminOrVet)
    {
        var query = _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.Ad.ToLower() == hayvanAdi.ToLower());

        if (!isAdminOrVet && userId is not null)
            query = query.Where(a => a.EvcilHayvan!.SahipId == userId);

        return await query.OrderByDescending(a => a.YapildigiTarih).ToListAsync();
    }

    public async Task AddAsiAsync(AsiKaydi asi)
    {
        _context.AsiKayitlari.Add(asi);
        await _context.SaveChangesAsync();
    }

    public async Task<AsiKaydi?> GetAsiByIdAsync(int id) =>
        await _context.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);

    public async Task UpdateAsiAsync(AsiKaydi asi)
    {
        _context.AsiKayitlari.Update(asi);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsiAsync(int id, string userId, bool isAdminOrVet)
    {
        var asi = await _context.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi is null) return false;
        if (!isAdminOrVet && asi.EvcilHayvan?.SahipId != userId) return false;

        _context.AsiKayitlari.Remove(asi);
        await _context.SaveChangesAsync();
        return true;
    }
}