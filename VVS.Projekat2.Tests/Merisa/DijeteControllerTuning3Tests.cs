using System.Security.Claims;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace VVS.Projekat2.Tests.Merisa;

[TestClass]
public class DijeteControllerTuning3Tests
{
    [TestMethod]
    public async Task UnosPodatakaTuning3_UnicodeRazmaci_IstiNormalizovaniUpisKaoOriginal()
    {
        const string imeSaRazmacima = "  Amar\t \nHadžić\u00A0\u2003";

        var original = await Izvrsi(imeSaRazmacima, tuning3: false);
        var tuning3 = await Izvrsi(imeSaRazmacima, tuning3: true);

        Assert.AreEqual(original.Rezultat, tuning3.Rezultat);
        Assert.AreEqual("RedirectToActionResult", tuning3.Rezultat);
        Assert.AreEqual(original.Ime, tuning3.Ime);
        Assert.AreEqual("Amar Hadžić", tuning3.Ime);
        Assert.AreEqual(original.Napomena, tuning3.Napomena);
        CollectionAssert.AreEqual(original.Alergije, tuning3.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, tuning3.Bolesti);
        CollectionAssert.AreEqual(original.Greske, tuning3.Greske);
    }

    [TestMethod]
    public async Task UnosPodatakaTuning3_SamoWhitespace_IstiValidationErrorKaoOriginal()
    {
        var original = await Izvrsi(" \t\r\n\u00A0\u2003 ", tuning3: false);
        var tuning3 = await Izvrsi(" \t\r\n\u00A0\u2003 ", tuning3: true);

        Assert.AreEqual(original.Rezultat, tuning3.Rezultat);
        Assert.AreEqual("ViewResult", tuning3.Rezultat);
        Assert.AreEqual(original.Ime, tuning3.Ime);
        Assert.AreEqual("Postojeće Ime", tuning3.Ime);
        CollectionAssert.AreEqual(original.Greske, tuning3.Greske);
        CollectionAssert.AreEqual(original.Alergije, tuning3.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, tuning3.Bolesti);
    }

    private static async Task<RezultatUnosa> Izvrsi(string ime, bool tuning3)
    {
        const int roditeljId = 1;
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), new InMemoryDatabaseRoot())
            .Options;
        int dijeteId;
        using (var context = new ApplicationDbContext(options))
        {
            var dijete = new Dijete
            {
                ImePrezime = "Postojeće Ime",
                IdentifikacioniKod = "TEST0001",
                DatumRodjenja = DateTime.Today.AddYears(-5),
                DodatnaNapomena = "Postojeća napomena",
                RoditeljId = roditeljId,
                Aktivno = true
            };
            context.Djeca.Add(dijete);
            await context.SaveChangesAsync();
            dijeteId = dijete.Id;
            context.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijeteId, Naziv = "Alergija A" });
            context.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijeteId, Naziv = "Bolest A" });
            await context.SaveChangesAsync();
        }

        var roditelj = new Korisnik { Id = roditeljId, UserName = "roditelj" };
        var userManager = new Mock<UserManager<Korisnik>>(
            Mock.Of<IUserStore<Korisnik>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        userManager.Setup(manager => manager.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(roditelj);

        IActionResult rezultat;
        string[] greske;
        using (var context = new ApplicationDbContext(options))
        {
            var controller = new DijeteController(context, userManager.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
            var model = new UnosPodatakaViewModel
            {
                DijeteId = dijeteId,
                ImePrezime = ime,
                DatumRodjenja = DateTime.Today.AddYears(-4),
                DodatnaNapomena = "Nova napomena",
                Alergije = new List<string> { "Mlijeko", "Jaja", "Kikiriki" },
                Bolesti = new List<string> { "Astma", "Dijabetes", "Ekcem" }
            };
            rezultat = tuning3
                ? await controller.UnosPodatakaTuning3(model)
                : await controller.UnosPodataka(model);
            greske = controller.ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .ToArray();
        }

        using var verification = new ApplicationDbContext(options);
        var sacuvano = await verification.Djeca
            .Include(dijete => dijete.Alergije)
            .Include(dijete => dijete.Bolesti)
            .SingleAsync(dijete => dijete.Id == dijeteId);

        return new RezultatUnosa(
            rezultat.GetType().Name,
            sacuvano.ImePrezime,
            sacuvano.DodatnaNapomena,
            greske,
            sacuvano.Alergije.Select(alergija => alergija.Naziv).OrderBy(naziv => naziv).ToArray(),
            sacuvano.Bolesti.Select(bolest => bolest.Naziv).OrderBy(naziv => naziv).ToArray());
    }

    private sealed record RezultatUnosa(
        string Rezultat,
        string Ime,
        string Napomena,
        string[] Greske,
        string[] Alergije,
        string[] Bolesti);
}
