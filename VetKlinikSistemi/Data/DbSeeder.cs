using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinikSistemi.Models.Entities;

namespace VetKlinikSistemi.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var context = services.GetRequiredService<ApplicationDbContext>();

        string[] roller = { "Admin", "Veteriner", "Uye" };
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        const string adminEmail = "b241200552@sakarya.edu.tr";
        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                AdSoyad = "Sistem Yöneticisi",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, "sau");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        if (!context.Klinikler.Any())
        {
            context.Klinikler.Add(new Klinik
            {
                Ad = "Sakarya Merkez Veteriner Kliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 000 00 00",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            });
            await context.SaveChangesAsync();
        }

        var ilkKlinik = context.Klinikler.FirstOrDefault();
        if (ilkKlinik is not null)
        {
            var ornekHizmetler = new List<Hizmet>
            {
                new() { KlinikId = ilkKlinik.Id, Ad = "Kısırlaştırma", Aciklama = "Genel anestezi altında güvenli kısırlaştırma operasyonu.", SureDakika = 90, Ucret = 3500 },
                new() { KlinikId = ilkKlinik.Id, Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı.", SureDakika = 45, Ucret = 1500 },
                new() { KlinikId = ilkKlinik.Id, Ad = "Tıraş ve Bakım", Aciklama = "Irka uygun hijyenik tıraş, tırnak kesimi ve kulak temizliği.", SureDakika = 60, Ucret = 900 },
                new() { KlinikId = ilkKlinik.Id, Ad = "İç-Dış Parazit Uygulaması", Aciklama = "Kedi ve köpekler için koruyucu parazit tedavisi.", SureDakika = 20, Ucret = 450 },
                new() { KlinikId = ilkKlinik.Id, Ad = "Mikroçip Uygulaması", Aciklama = "Yasal kimliklendirme için mikroçip takılması ve pasaport kaydı.", SureDakika = 15, Ucret = 600 }
            };

            foreach (var h in ornekHizmetler)
            {
                if (!context.Hizmetler.Any(x => x.Ad == h.Ad))
                    context.Hizmetler.Add(h);
            }
            await context.SaveChangesAsync();

            var tumHizmetler = context.Hizmetler.ToList();

            // Ali Aliyev'e sadece Genel Muayene kalsın
            var aliVet = await context.Veterinerler
                .Include(x => x.VeterinerHizmetler)
                .FirstOrDefaultAsync(x => x.AdSoyad.Contains("Ali"));
            if (aliVet is not null)
            {
                aliVet.VeterinerHizmetler.Clear();
                var genelMuayene = tumHizmetler.FirstOrDefault(h => h.Ad == "Genel Muayene");
                if (genelMuayene is not null)
                    aliVet.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = aliVet.Id, HizmetId = genelMuayene.Id });
            }

            var ornekVeterinerler = new[]
            {
                new { Ad = "Dr. Elif Kaya", Email = "elif.vet@sakarya.edu.tr", Uzmanlik = "Cerrahi", Hizmetler = new[] { "Kısırlaştırma", "Diş Temizliği" } },
                new { Ad = "Dr. Mert Demir", Email = "mert.vet@sakarya.edu.tr", Uzmanlik = "Dermatoloji", Hizmetler = new[] { "Tıraş ve Bakım", "İç-Dış Parazit Uygulaması" } },
                new { Ad = "Dr. Zeynep Arslan", Email = "zeynep.vet@sakarya.edu.tr", Uzmanlik = "Egzotik Hayvan", Hizmetler = new[] { "Kuduz Aşısı", "Mikroçip Uygulaması" } }
            };

            foreach (var v in ornekVeterinerler)
            {
                var vetUser = await userManager.FindByEmailAsync(v.Email);
                if (vetUser is null)
                {
                    vetUser = new AppUser
                    {
                        UserName = v.Email,
                        Email = v.Email,
                        AdSoyad = v.Ad,
                        EmailConfirmed = true
                    };
                    var res = await userManager.CreateAsync(vetUser, "sau");
                    if (!res.Succeeded) continue;
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");

                    var vet = new Veteriner
                    {
                        AppUserId = vetUser.Id,
                        KlinikId = ilkKlinik.Id,
                        AdSoyad = v.Ad,
                        UzmanlikAlani = v.Uzmanlik
                    };

                    foreach (var h in tumHizmetler.Where(x => v.Hizmetler.Contains(x.Ad)))
                        vet.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = h.Id });

                    DayOfWeek[] isGunleri = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
                    foreach (var gun in isGunleri)
                    {
                        vet.Musaitlikler.Add(new VeterinerMusaitlik
                        {
                            Gun = gun,
                            BaslangicSaati = new TimeSpan(9, 0, 0),
                            BitisSaati = new TimeSpan(17, 0, 0)
                        });
                    }

                    context.Veterinerler.Add(vet);
                }
                else
                {
                    var mevcutVet = await context.Veterinerler
                        .Include(x => x.VeterinerHizmetler)
                        .FirstOrDefaultAsync(x => x.AppUserId == vetUser.Id);

                    if (mevcutVet is not null)
                    {
                        mevcutVet.VeterinerHizmetler.Clear();
                        foreach (var h in tumHizmetler.Where(x => v.Hizmetler.Contains(x.Ad)))
                            mevcutVet.VeterinerHizmetler.Add(new VeterinerHizmet { VeterinerId = mevcutVet.Id, HizmetId = h.Id });
                    }
                }
            }
            await context.SaveChangesAsync();
        }
    }
}