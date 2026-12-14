using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinikSistemi.Models;
using VetKlinikSistemi.Services;

namespace VetKlinikSistemi.Controllers;

public class HomeController : Controller
{
    private readonly KlinikService _klinikService;

    public HomeController(KlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Klinikler = await _klinikService.GetKliniklerAsync();
        ViewBag.Hizmetler = await _klinikService.GetHizmetlerAsync();
        ViewBag.Veterinerler = await _klinikService.GetVeterinerlerAsync();
        return View();
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
