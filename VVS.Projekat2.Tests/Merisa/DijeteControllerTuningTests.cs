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
public class DijeteControllerTuningTests
{
    private const int RoditeljId = 1;

    [TestMethod]
    public async Task UnosPodatakaTuning1_ValidniPodaci_IstiRezultatIBazaKaoOriginal()
    {
        var modelFactory = (int id) => new UnosPodatakaViewModel
        {
            DijeteId = id,
            ImePrezime = "  Amar    Hadžić  ",
            DatumRodjenja = DateTime.Today.AddYears(-4),
            DodatnaNapomena = "  Nova napomena  ",
            Alergije = new List<string> { "Mlijeko", "  ", "Jaja", "Kikiriki" },
            Bolesti = new List<string> { "Astma", "Dijabetes", "Ekcem" }
        };

        var original = await Izvrsi(modelFactory, tuning: false);
        var tuned = await Izvrsi(modelFactory, tuning: true);

        Assert.AreEqual(original.ResultType, tuned.ResultType);
        Assert.AreEqual("RedirectToActionResult", tuned.ResultType);
        Assert.AreEqual("RoditeljHome", tuned.ActionName);
        Assert.AreEqual("Home", tuned.ControllerName);
        Assert.AreEqual(original.ImePrezime, tuned.ImePrezime);
        Assert.AreEqual("Amar Hadžić", tuned.ImePrezime);
        Assert.AreEqual(original.Napomena, tuned.Napomena);
        Assert.AreEqual("Nova napomena", tuned.Napomena);
        CollectionAssert.AreEqual(original.Alergije, tuned.Alergije);
        CollectionAssert.AreEqual(new[] { "Jaja", "Kikiriki", "Mlijeko" }, tuned.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, tuned.Bolesti);
        CollectionAssert.AreEqual(new[] { "Astma", "Dijabetes", "Ekcem" }, tuned.Bolesti);
        CollectionAssert.AreEqual(original.Errors, tuned.Errors);
    }

    [TestMethod]
    public async Task UnosPodatakaTuning1_NevalidniPodaci_IsteGreskeIBezPromjeneBaze()
    {
        var modelFactory = (int id) => new UnosPodatakaViewModel
        {
            DijeteId = id,
            ImePrezime = "amar",
            DatumRodjenja = DateTime.Today.AddMonths(-1),
            DodatnaNapomena = "Pokušaj izmjene",
            Alergije = new List<string> { "Mlijeko", " mlijeko ", new string('a', 101) },
            Bolesti = new List<string> { new string('b', 101), "Astma", "ASTMA" }
        };

        var original = await Izvrsi(modelFactory, tuning: false);
        var tuned = await Izvrsi(modelFactory, tuning: true);

        Assert.AreEqual(original.ResultType, tuned.ResultType);
        Assert.AreEqual("ViewResult", tuned.ResultType);
        CollectionAssert.AreEquivalent(original.Errors, tuned.Errors);
        CollectionAssert.AreEquivalent(
            new[]
            {
                "Ime i prezime djeteta moraju imati najmanje dvije riječi. Svaka riječ mora početi velikim slovom i sadržavati samo slova.",
                "Datum rođenja mora biti u prošlosti, dijete mora imati najmanje 3 mjeseca i najviše 7 godina.",
                "Svaka alergija može imati najviše 100 slova.",
                "Svaka bolest/stanje može imati najviše 100 slova.",
                "Lista alergija sadrži duplikate.",
                "Lista bolesti sadrži duplikate."
            }, tuned.Errors);
        Assert.AreEqual(original.ImePrezime, tuned.ImePrezime);
        Assert.AreEqual("Postojeće Ime", tuned.ImePrezime);
        Assert.AreEqual(original.Napomena, tuned.Napomena);
        Assert.AreEqual("Postojeća napomena", tuned.Napomena);
        CollectionAssert.AreEqual(original.Alergije, tuned.Alergije);
        CollectionAssert.AreEqual(new[] { "Postojeća alergija" }, tuned.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, tuned.Bolesti);
        CollectionAssert.AreEqual(new[] { "Postojeća bolest" }, tuned.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaTuning1_NullListeINapomena_IstaPraznaStanjaKaoOriginal()
    {
        var modelFactory = (int id) => new UnosPodatakaViewModel
        {
            DijeteId = id,
            ImePrezime = "Amar Hadžić",
            DatumRodjenja = DateTime.Today.AddYears(-4),
            DodatnaNapomena = null,
            Alergije = null!,
            Bolesti = null!
        };

        var original = await Izvrsi(modelFactory, tuning: false);
        var tuned = await Izvrsi(modelFactory, tuning: true);

        Assert.AreEqual(original.ResultType, tuned.ResultType);
        Assert.AreEqual("RedirectToActionResult", tuned.ResultType);
        Assert.AreEqual(original.Napomena, tuned.Napomena);
        Assert.AreEqual(string.Empty, tuned.Napomena);
        CollectionAssert.AreEqual(original.Alergije, tuned.Alergije);
        Assert.AreEqual(0, tuned.Alergije.Length);
        CollectionAssert.AreEqual(original.Bolesti, tuned.Bolesti);
        Assert.AreEqual(0, tuned.Bolesti.Length);
    }

    private static async Task<RezultatUnosa> Izvrsi(
        Func<int, UnosPodatakaViewModel> napraviModel, bool tuning)
    {
        var root = new InMemoryDatabaseRoot();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), root)
            .Options;
        int dijeteId;
        using (var context = new ApplicationDbContext(options))
        {
            context.Users.Add(new Korisnik { Id = RoditeljId, UserName = "roditelj" });
            var dijete = new Dijete
            {
                ImePrezime = "Postojeće Ime",
                IdentifikacioniKod = "TEST0001",
                DatumRodjenja = DateTime.Today.AddYears(-5),
                DodatnaNapomena = "Postojeća napomena",
                RoditeljId = RoditeljId,
                Aktivno = true
            };
            context.Djeca.Add(dijete);
            await context.SaveChangesAsync();
            dijeteId = dijete.Id;
            context.AlergijeDjece.Add(new AlergijaDjeteta
            {
                DijeteId = dijeteId,
                Naziv = "Postojeća alergija"
            });
            context.BolestiDjece.Add(new BolestDjeteta
            {
                DijeteId = dijeteId,
                Naziv = "Postojeća bolest"
            });
            await context.SaveChangesAsync();
        }

        var roditelj = new Korisnik { Id = RoditeljId, UserName = "roditelj" };
        var userManager = new Mock<UserManager<Korisnik>>(
            Mock.Of<IUserStore<Korisnik>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        userManager
            .Setup(manager => manager.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(roditelj);

        string resultType;
        string? actionName = null;
        string? controllerName = null;
        string[] errors;
        using (var context = new ApplicationDbContext(options))
        {
            var controller = new DijeteController(context, userManager.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
            var model = napraviModel(dijeteId);
            var result = tuning
                ? await controller.UnosPodatakaTuning1(model)
                : await controller.UnosPodataka(model);

            resultType = result.GetType().Name;
            if (result is RedirectToActionResult redirect)
            {
                actionName = redirect.ActionName;
                controllerName = redirect.ControllerName;
            }
            errors = controller.ModelState.Values
                .SelectMany(entry => entry.Errors)
                .Select(error => error.ErrorMessage)
                .ToArray();
        }

        using var verification = new ApplicationDbContext(options);
        var savedChild = await verification.Djeca
            .Include(child => child.Alergije)
            .Include(child => child.Bolesti)
            .SingleAsync(child => child.Id == dijeteId);

        return new RezultatUnosa(
            resultType,
            actionName,
            controllerName,
            errors,
            savedChild.ImePrezime,
            savedChild.DodatnaNapomena,
            savedChild.Alergije.Select(allergy => allergy.Naziv).OrderBy(name => name).ToArray(),
            savedChild.Bolesti.Select(disease => disease.Naziv).OrderBy(name => name).ToArray());
    }

    private sealed record RezultatUnosa(
        string ResultType,
        string? ActionName,
        string? ControllerName,
        string[] Errors,
        string ImePrezime,
        string Napomena,
        string[] Alergije,
        string[] Bolesti);
}
