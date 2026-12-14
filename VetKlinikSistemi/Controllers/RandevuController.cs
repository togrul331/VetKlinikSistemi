using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinikSistemi.Models.Entities;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly RandevuService _randevuService;
    private readonly EvcilHayvanService _hayvanService;
    private readonly KlinikService _klinikService;

    public RandevuController(
        RandevuService randevuService,
        EvcilHayvanService hayvanService,
        KlinikService klinikService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _klinikService = klinikService;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole("Admin");
    private bool IsVet => User.IsInRole("Veteriner");

    public async Task<IActionResult> Index()
    {
        List<Randevu> randevular;
        if (IsAdmin)
            randevular = await _randevuService.GetTumRandevularAsync();
        else if (IsVet)
            randevular = await _randevuService.GetVeterinerRandevulariAsync(CurrentUserId);
        else
            randevular = await _randevuService.GetKullaniciRandevulariAsync(CurrentUserId);

        return View(randevular);
    }

    public async Task<IActionResult> Details(int id)
    {
        var r = await _randevuService.GetRandevuDetayAsync(id, CurrentUserId, IsAdmin, IsVet);
        if (r is null) return Forbid();
        return View(r);
    }

    public async Task<IActionResult> Create(int? hizmetId = null)
    {
        ViewBag.Hayvanlar = new SelectList(await _hayvanService.GetKullaniciHayvanlariAsync(CurrentUserId), "Id", "Ad");
        ViewBag.Hizmetler = await _klinikService.GetHizmetlerAsync();
        ViewBag.Veterinerler = await _klinikService.GetVeterinerlerAsync();
        ViewBag.SeciliHizmetId = hizmetId;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
    {
        var slotlar = await _randevuService.GetUygunSaatlerAsync(hizmetId, tarih);
        return Json(slotlar);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int evcilHayvanId, int hizmetId, int veterinerId, DateTime tarih, string saat)
    {
        if (!TimeSpan.TryParse(saat, out var saatSpan))
        {
            ModelState.AddModelError(string.Empty, "Geçerli bir saat seçiniz.");
        }
        else
        {
            var randevuTarihi = tarih.Date.Add(saatSpan);
            var (basarili, mesaj, _) = await _randevuService.RandevuOlusturAsync(
                CurrentUserId, evcilHayvanId, veterinerId, hizmetId, randevuTarihi);

            if (basarili)
            {
                TempData["Basari"] = mesaj;
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, mesaj);
        }

        ViewBag.Hayvanlar = new SelectList(await _hayvanService.GetKullaniciHayvanlariAsync(CurrentUserId), "Id", "Ad", evcilHayvanId);
        ViewBag.Hizmetler = await _klinikService.GetHizmetlerAsync();
        ViewBag.Veterinerler = await _klinikService.GetVeterinerlerAsync();
        ViewBag.SeciliHizmetId = hizmetId;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Onayla(int id)
    {
        await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Onaylandi, null, CurrentUserId, IsAdmin);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Reddet(int id)
    {
        await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Reddedildi, null, CurrentUserId, IsAdmin);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Tamamla(int id, string? muayeneNotu)
    {
        await _randevuService.DurumGuncelleAsync(id, RandevuDurumu.Tamamlandi, muayeneNotu, CurrentUserId, IsAdmin);
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        await _randevuService.IptalEtAsync(id, CurrentUserId, IsAdmin);
        return RedirectToAction(nameof(Index));
    }
}