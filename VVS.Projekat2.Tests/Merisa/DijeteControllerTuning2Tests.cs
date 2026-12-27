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
public class DijeteControllerTuning2Tests
{
    [TestMethod]
    public async Task UnosPodatakaTuning2_ValidneListe_IstiUpisKaoOriginal()
    {
        var original = await Izvrsi(tuning2: false, validno: true);
        var tuning2 = await Izvrsi(tuning2: true, validno: true);

        Assert.AreEqual(original.Rezultat, tuning2.Rezultat);
        Assert.AreEqual("RedirectToActionResult", tuning2.Rezultat);
        Assert.AreEqual("RoditeljHome", tuning2.Akcija);
        Assert.AreEqual("Home", tuning2.Kontroler);
        Assert.AreEqual(original.Ime, tuning2.Ime);
        Assert.AreEqual(original.Napomena, tuning2.Napomena);
        CollectionAssert.AreEqual(original.Alergije, tuning2.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, tuning2.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaTuning2_NevalidneListe_IsteGreskeIBezUpisaKaoOriginal()
    {
        var original = await Izvrsi(tuning2: false, validno: false);
        var tuning2 = await Izvrsi(tuning2: true, validno: false);

        Assert.AreEqual(original.Rezultat, tuning2.Rezultat);
        Assert.AreEqual("ViewResult", tuning2.Rezultat);
        CollectionAssert.AreEqual(original.Greske, tuning2.Greske);
        CollectionAssert.AreEqual(original.Alergije, tuning2.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, tuning2.Bolesti);
        Assert.AreEqual(original.Ime, tuning2.Ime);
        Assert.AreEqual(original.Napomena, tuning2.Napomena);
    }

    private static async Task<RezultatUnosa> Izvrsi(bool tuning2, bool validno)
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
            context.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijeteId, Naziv = "Stara alergija" });
            context.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijeteId, Naziv = "Stara bolest" });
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
                ImePrezime = validno ? "Amar Hadžić" : "amar",
                DatumRodjenja = validno ? DateTime.Today.AddYears(-4) : DateTime.Today.AddMonths(-1),
                DodatnaNapomena = validno ? "Nova napomena" : "Ne smije se upisati",
                Alergije = validno
                    ? new List<string> { "Mlijeko", "Jaja", "Kikiriki", "Lješnjak" }
                    : new List<string> { "Mlijeko", " mlijeko ", new string('a', 101) },
                Bolesti = validno
                    ? new List<string> { "Astma", "Dijabetes", "Ekcem", "Rinitis" }
                    : new List<string> { "Astma", "ASTMA", new string('b', 101) }
            };
            rezultat = tuning2
                ? await controller.UnosPodatakaTuning2(model)
                : await controller.UnosPodataka(model);
            greske = controller.ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .OrderBy(error => error)
                .ToArray();
        }

        using var verification = new ApplicationDbContext(options);
        var sacuvano = await verification.Djeca
            .Include(dijete => dijete.Alergije)
            .Include(dijete => dijete.Bolesti)
            .SingleAsync(dijete => dijete.Id == dijeteId);

        var redirect = rezultat as RedirectToActionResult;
        return new RezultatUnosa(
            rezultat.GetType().Name,
            redirect?.ActionName,
            redirect?.ControllerName,
            greske,
            sacuvano.ImePrezime,
            sacuvano.DodatnaNapomena,
            sacuvano.Alergije.Select(alergija => alergija.Naziv).OrderBy(naziv => naziv).ToArray(),
            sacuvano.Bolesti.Select(bolest => bolest.Naziv).OrderBy(naziv => naziv).ToArray());
    }

    private sealed record RezultatUnosa(
        string Rezultat,
        string? Akcija,
        string? Kontroler,
        string[] Greske,
        string Ime,
        string Napomena,
        string[] Alergije,
        string[] Bolesti);
}
