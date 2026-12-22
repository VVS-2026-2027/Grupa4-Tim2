using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Threading.Tasks;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using EVrtic.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace eVrticSistem.Tests.Sureja;

[TestClass]
[DoNotParallelize]
public class PosaljiObavijestPerformanseTests
{
    public TestContext TestContext { get; set; } = null!;

    // Mjerenje početne verzije za kasnije poređenje s V1, V2 i V3.
    // Isti scenario mora se koristiti za sve verzije.
    [TestMethod]
    [TestCategory("Performanse")]
    public async Task IzmjeriV0()
    {
        const int brojRoditelja = 500;
        const int zagrijavanje = 5;
        const int brojPokretanja = 100;

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var context = new ApplicationDbContext(options);

        var odgajatelj = new Odgajatelj
        {
            Id = 1,
            ImePrezime = "Test Odgajatelj"
        };

        context.Odgajatelji.Add(odgajatelj);

        for (int i = 0; i < brojRoditelja; i++)
        {
            context.Roditelji.Add(new Roditelj
            {
                Id = i + 2,
                ImePrezime = $"Roditelj {i}",
                Email = $"roditelj{i}@example.com"
            });
        }

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var store = new Mock<IUserStore<Korisnik>>();

        using var userManager = new Mock<UserManager<Korisnik>>(
            store.Object,
            null!, null!, null!, null!,
            null!, null!, null!, null!).Object;

        Mock.Get(userManager)
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(odgajatelj);

        // U ovom scenariju e-mail nije uključen.
        var emailService = new Mock<IEmailService>(MockBehavior.Strict);

        var tempDataProvider = new Mock<ITempDataProvider>();

        tempDataProvider
            .Setup(p => p.LoadTempData(It.IsAny<HttpContext>()))
            .Returns(() => new Dictionary<string, object>());

        var httpContext = new DefaultHttpContext();

        using var controller = new ObavijestController(
            context,
            userManager,
            emailService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };

        var input = new PosaljiObavijestInputModel
        {
            Prima = "svi",
            Naslov = "Roditeljski sastanak",
            Poruka = "Sastanak je u petak.",
            PutemAplikacije = true,
            PutemEmaila = false
        };

        async Task PripremiPokretanje()
        {
            // Čišćenje prethodnih rezultata je izvan mjerenja.
            var prethodneObavijesti = await context.Obavijesti
                .ToListAsync();

            context.Obavijesti.RemoveRange(prethodneObavijesti);

            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            controller.TempData = new TempDataDictionary(
                httpContext,
                tempDataProvider.Object);
        }

        async Task ProvjeriRezultat(IActionResult rezultat)
        {
            // Provjere su izvan mjerenja.
            Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

            Assert.AreEqual(
                "OdgajateljObavijesti",
                ((RedirectToActionResult)rezultat).ActionName);

            Assert.AreEqual(
                brojRoditelja,
                await context.Obavijesti.CountAsync());
        }

        // Zagrijavanje: JIT i početna inicijalizacija
        // ne ulaze u konačan prosjek.
        for (int i = 0; i < zagrijavanje; i++)
        {
            await PripremiPokretanje();

            var rezultat = await controller.PosaljiObavijest(input);

            await ProvjeriRezultat(rezultat);
        }

        double ukupnoMilisekundi = 0;
        long ukupnoAlociranoBajtova = 0;

        for (int i = 0; i < brojPokretanja; i++)
        {
            await PripremiPokretanje();

            long memorijaPrije = GC.GetTotalAllocatedBytes(true);
            long pocetak = Stopwatch.GetTimestamp();

            var rezultat = await controller.PosaljiObavijest(input);

            long kraj = Stopwatch.GetTimestamp();
            long memorijaPoslije = GC.GetTotalAllocatedBytes(true);

            ukupnoMilisekundi +=
                (kraj - pocetak) * 1000.0 / Stopwatch.Frequency;

            ukupnoAlociranoBajtova += memorijaPoslije - memorijaPrije;

            await ProvjeriRezultat(rezultat);
        }

        emailService.VerifyNoOtherCalls();

        double prosjecnoVrijeme =
            ukupnoMilisekundi / brojPokretanja;

        double prosjecnaMemorija =
            (double)ukupnoAlociranoBajtova / brojPokretanja;

        TestContext.WriteLine(
            "Verzija: V0");

        TestContext.WriteLine(
            $"Broj roditelja: {brojRoditelja}");

        TestContext.WriteLine(
            $"Zagrijavanje: {zagrijavanje}");

        TestContext.WriteLine(
            $"Broj mjerenih pokretanja: {brojPokretanja}");

        TestContext.WriteLine(
            "Prosječno vrijeme po pozivu: " +
            prosjecnoVrijeme.ToString(
                "F3",
                CultureInfo.InvariantCulture) +
            " ms");

        TestContext.WriteLine(
            "Prosječno alocirano po pozivu: " +
            prosjecnaMemorija.ToString(
                "F0",
                CultureInfo.InvariantCulture) +
            " B");

        TestContext.WriteLine(
            "Prosječno alocirano po pozivu: " +
            (prosjecnaMemorija / 1024.0).ToString(
                "F2",
                CultureInfo.InvariantCulture) +
            " KiB");
    }
}