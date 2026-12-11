using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinikSistemi.Models.Entities;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Controllers;

[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly EvcilHayvanService _hayvanService;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanController(EvcilHayvanService hayvanService, IWebHostEnvironment env)
    {
        _hayvanService = hayvanService;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdminOrVet => User.IsInRole("Admin") || User.IsInRole("Veteriner");

    public async Task<IActionResult> Index()
    {
        var liste = await _hayvanService.GetKullaniciHayvanlariAsync(CurrentUserId);
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _hayvanService.GetHayvanDetayAsync(id, CurrentUserId, IsAdminOrVet);
        if (hayvan is null) return Forbid();
        return View(hayvan);
    }

    public IActionResult Create() => View(new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvan model, IFormFile? fotograf)
    {
        model.SahipId = CurrentUserId;
        ModelState.Remove(nameof(EvcilHayvan.SahipId));

        if (!ModelState.IsValid) return View(model);

        if (fotograf is not null && fotograf.Length > 0)
            model.FotografYolu = await KaydetFotografAsync(fotograf);

        await _hayvanService.CreateHayvanAsync(model);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _hayvanService.GetHayvanDetayAsync(id, CurrentUserId, User.IsInRole("Admin"));
        if (hayvan is null) return Forbid();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EvcilHayvan model, IFormFile? fotograf)
    {
        var mevcut = await _hayvanService.GetHayvanDetayAsync(model.Id, CurrentUserId, User.IsInRole("Admin"));
        if (mevcut is null) return Forbid();

        ModelState.Remove(nameof(EvcilHayvan.SahipId));
        if (!ModelState.IsValid) return View(model);

        mevcut.Ad = model.Ad;
        mevcut.Tur = model.Tur;
        mevcut.Irk = model.Irk;
        mevcut.DogumTarihi = model.DogumTarihi;
        mevcut.Kilo = model.Kilo;

        if (fotograf is not null && fotograf.Length > 0)
            mevcut.FotografYolu = await KaydetFotografAsync(fotograf);

        await _hayvanService.UpdateHayvanAsync(mevcut);
        return RedirectToAction(nameof(Details), new { id = mevcut.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var silindi = await _hayvanService.DeleteHayvanAsync(id, CurrentUserId, User.IsInRole("Admin"));
        if (!silindi) return Forbid();
        return RedirectToAction(nameof(Index));
    }

    // --- AŞI KAYDI CRUD ---
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAsi(AsiKaydi asi)
    {
        var hayvan = await _hayvanService.GetHayvanDetayAsync(asi.EvcilHayvanId, CurrentUserId, IsAdminOrVet);
        if (hayvan is null) return Forbid();

        if (ModelState.IsValid)
            await _hayvanService.AddAsiAsync(asi);

        return RedirectToAction(nameof(Details), new { id = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> EditAsi(int id)
    {
        var asi = await _hayvanService.GetAsiByIdAsync(id);
        if (asi is null) return NotFound();
        if (!IsAdminOrVet && asi.EvcilHayvan?.SahipId != CurrentUserId) return Forbid();
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditAsi(AsiKaydi model)
    {
        var mevcut = await _hayvanService.GetAsiByIdAsync(model.Id);
        if (mevcut is null) return NotFound();
        if (!IsAdminOrVet && mevcut.EvcilHayvan?.SahipId != CurrentUserId) return Forbid();

        if (!ModelState.IsValid) return View(model);

        mevcut.AsiAdi = model.AsiAdi;
        mevcut.YapildigiTarih = model.YapildigiTarih;
        mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi;
        mevcut.Notlar = model.Notlar;

        await _hayvanService.UpdateAsiAsync(mevcut);
        return RedirectToAction(nameof(Details), new { id = mevcut.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAsi(int id, int evcilHayvanId)
    {
        var silindi = await _hayvanService.DeleteAsiAsync(id, CurrentUserId, IsAdminOrVet);
        if (!silindi) return Forbid();
        return RedirectToAction(nameof(Details), new { id = evcilHayvanId });
    }

    private async Task<string> KaydetFotografAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var dosyaAdi = $"{Guid.NewGuid()}{Path.GetExtension(dosya.FileName)}";
        var tamYol = Path.Combine(klasor, dosyaAdi);
        using var stream = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(stream);
        return $"/uploads/{dosyaAdi}";
    }
}