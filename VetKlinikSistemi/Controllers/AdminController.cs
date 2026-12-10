using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinikSistemi.Models.Entities;
using VetKlinikSistemi.Models.ViewModels;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly KlinikService _klinikService;

    public AdminController(KlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.KlinikSayisi = (await _klinikService.GetKliniklerAsync()).Count;
        ViewBag.HizmetSayisi = (await _klinikService.GetHizmetlerAsync()).Count;
        ViewBag.VeterinerSayisi = (await _klinikService.GetVeterinerlerAsync()).Count;
        return View();
    }

    // --- KLİNİKLER ---
    public async Task<IActionResult> Klinikler() =>
        View(await _klinikService.GetKliniklerAsync());

    public IActionResult CreateKlinik() => View(new Klinik());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateKlinik(Klinik klinik)
    {
        if (!ModelState.IsValid) return View(klinik);
        await _klinikService.CreateKlinikAsync(klinik);
        return RedirectToAction(nameof(Klinikler));
    }

    public async Task<IActionResult> EditKlinik(int id)
    {
        var klinik = await _klinikService.GetKlinikByIdAsync(id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditKlinik(Klinik klinik)
    {
        if (!ModelState.IsValid) return View(klinik);
        await _klinikService.UpdateKlinikAsync(klinik);
        return RedirectToAction(nameof(Klinikler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteKlinik(int id)
    {
        await _klinikService.DeleteKlinikAsync(id);
        return RedirectToAction(nameof(Klinikler));
    }

    // --- HİZMETLER ---
    public async Task<IActionResult> Hizmetler() =>
        View(await _klinikService.GetHizmetlerAsync());

    public async Task<IActionResult> CreateHizmet()
    {
        ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad");
        return View(new Hizmet());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateHizmet(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }
        await _klinikService.CreateHizmetAsync(hizmet);
        return RedirectToAction(nameof(Hizmetler));
    }

    public async Task<IActionResult> EditHizmet(int id)
    {
        var hizmet = await _klinikService.GetHizmetByIdAsync(id);
        if (hizmet is null) return NotFound();
        ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad", hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditHizmet(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }
        await _klinikService.UpdateHizmetAsync(hizmet);
        return RedirectToAction(nameof(Hizmetler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHizmet(int id)
    {
        await _klinikService.DeleteHizmetAsync(id);
        return RedirectToAction(nameof(Hizmetler));
    }

    // --- VETERİNERLER ---
    public async Task<IActionResult> Veterinerler() =>
        View(await _klinikService.GetVeterinerlerAsync());

    public async Task<IActionResult> CreateVeteriner()
    {
        ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad");
        ViewBag.Hizmetler = await _klinikService.GetHizmetlerAsync();
        return View(new VeterinerCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVeteriner(VeterinerCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad", model.KlinikId);
            ViewBag.Hizmetler = await _klinikService.GetHizmetlerAsync();
            return View(model);
        }

        var (basarili, hata) = await _klinikService.CreateVeterinerAsync(
            model.AdSoyad, model.Email, model.Sifre, model.KlinikId, model.UzmanlikAlani, model.SeciliHizmetIds);

        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Veteriner eklenemedi.");
            ViewBag.Klinikler = new SelectList(await _klinikService.GetKliniklerAsync(), "Id", "Ad", model.KlinikId);
            ViewBag.Hizmetler = await _klinikService.GetHizmetlerAsync();
            return View(model);
        }

        return RedirectToAction(nameof(Veterinerler));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVeteriner(int id)
    {
        await _klinikService.DeleteVeterinerAsync(id);
        return RedirectToAction(nameof(Veterinerler));
    }

    // --- MÜSAİTLİK SAATLERİ ---
    public async Task<IActionResult> Musaitlikler(int id)
    {
        var vet = await _klinikService.GetVeterinerByIdAsync(id);
        if (vet is null) return NotFound();
        return View(vet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMusaitlik(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
    {
        if (bitisSaati > baslangicSaati)
        {
            await _klinikService.AddMusaitlikAsync(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati
            });
        }
        return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMusaitlik(int id, int veterinerId)
    {
        await _klinikService.DeleteMusaitlikAsync(id);
        return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
    }
}