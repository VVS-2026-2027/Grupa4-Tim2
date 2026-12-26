using System.Security.Claims;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace VVS.Projekat2.Tests.Merisa;

[TestClass]
public class DijeteControllerRefactoringTests
{
    [TestMethod]
    public async Task UnosPodatakaRefaktor1_ValidniPodaci_IstiUpisKaoOriginal()
    {
        var original = await Izvrsi(ime: "  Amar   Hadžić  ", validno: true);
        var refaktor = await Izvrsi(ime: "  Amar   Hadžić  ", validno: true, refaktor1: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("RedirectToActionResult", refaktor.Rezultat);
        Assert.AreEqual(original.Ime, refaktor.Ime);
        Assert.AreEqual("Amar Hadžić", refaktor.Ime);
        Assert.AreEqual(original.Napomena, refaktor.Napomena);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor1_DupliraneStavke_IsteGreskeKaoOriginal()
    {
        var original = await Izvrsi("Amar Hadžić", validno: false);
        var refaktor = await Izvrsi("Amar Hadžić", validno: false, refaktor1: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        CollectionAssert.AreEqual(original.Greske, refaktor.Greske);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor2_ValidniPodaci_IstiUpisKaoOriginal()
    {
        var original = await Izvrsi(ime: "  Amar   Hadžić  ", validno: true);
        var refaktor = await Izvrsi(ime: "  Amar   Hadžić  ", validno: true, refaktor2: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("RedirectToActionResult", refaktor.Rezultat);
        Assert.AreEqual(original.Ime, refaktor.Ime);
        Assert.AreEqual("Amar Hadžić", refaktor.Ime);
        Assert.AreEqual(original.Napomena, refaktor.Napomena);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor2_PredugackeIDupliraneStavke_IsteGreskeKaoOriginal()
    {
        var original = await Izvrsi("Amar Hadžić", validno: false, duzinaStavke: 101);
        var refaktor = await Izvrsi("Amar Hadžić", validno: false, duzinaStavke: 101, refaktor2: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("ViewResult", refaktor.Rezultat);
        CollectionAssert.AreEquivalent(original.Greske, refaktor.Greske);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor3_ValidniPodaci_IstiUpisKaoOriginal()
    {
        var original = await Izvrsi("  Amar   Hadžić  ", validno: true);
        var refaktor = await Izvrsi("  Amar   Hadžić  ", validno: true, refaktor3: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("RedirectToActionResult", refaktor.Rezultat);
        Assert.AreEqual(original.Ime, refaktor.Ime);
        Assert.AreEqual(original.Napomena, refaktor.Napomena);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor3_NevalidnoImeIDatum_IsteGreskeKaoOriginal()
    {
        var original = await Izvrsi("amar", validno: false);
        var refaktor = await Izvrsi("amar", validno: false, refaktor3: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("ViewResult", refaktor.Rezultat);
        CollectionAssert.AreEquivalent(original.Greske, refaktor.Greske);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor4_ValidniPodaci_IstiUpisKaoOriginal()
    {
        var original = await Izvrsi("  Amar   Hadžić  ", validno: true);
        var refaktor = await Izvrsi("  Amar   Hadžić  ", validno: true, refaktor4: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("RedirectToActionResult", refaktor.Rezultat);
        Assert.AreEqual(original.Ime, refaktor.Ime);
        Assert.AreEqual("Amar Hadžić", refaktor.Ime);
        Assert.AreEqual(original.Napomena, refaktor.Napomena);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor4_NevalidanDatum_IsteGreskeKaoOriginal()
    {
        var original = await Izvrsi("Amar Hadžić", validno: false);
        var refaktor = await Izvrsi("Amar Hadžić", validno: false, refaktor4: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("ViewResult", refaktor.Rezultat);
        CollectionAssert.AreEquivalent(original.Greske, refaktor.Greske);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor5_ValidniPodaci_IstiUpisKaoOriginal()
    {
        var original = await Izvrsi("  Amar   Hadžić  ", validno: true);
        var refaktor = await Izvrsi("  Amar   Hadžić  ", validno: true, refaktor5: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("RedirectToActionResult", refaktor.Rezultat);
        Assert.AreEqual(original.Ime, refaktor.Ime);
        Assert.AreEqual("Amar Hadžić", refaktor.Ime);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor5_DugeIDupliraneStavke_IsteGreskeKaoOriginal()
    {
        var original = await Izvrsi("Amar Hadžić", validno: false, duzinaStavke: 101);
        var refaktor = await Izvrsi("Amar Hadžić", validno: false, duzinaStavke: 101, refaktor5: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("ViewResult", refaktor.Rezultat);
        CollectionAssert.AreEquivalent(original.Greske, refaktor.Greske);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    [TestMethod]
    public async Task UnosPodatakaRefaktor1_GranicaOdStoZnakova_IstiRezultatKaoOriginal()
    {
        var original = await Izvrsi("Amar Hadžić", validno: true, duzinaStavke: 100);
        var refaktor = await Izvrsi("Amar Hadžić", validno: true, duzinaStavke: 100, refaktor1: true);

        Assert.AreEqual(original.Rezultat, refaktor.Rezultat);
        Assert.AreEqual("RedirectToActionResult", refaktor.Rezultat);
        CollectionAssert.AreEqual(original.Alergije, refaktor.Alergije);
        CollectionAssert.AreEqual(original.Bolesti, refaktor.Bolesti);
    }

    private static async Task<RezultatUnosa> Izvrsi(
        string ime, bool validno, bool refaktor1 = false, int duzinaStavke = 10,
        bool refaktor2 = false, bool refaktor3 = false, bool refaktor4 = false,
        bool refaktor5 = false)
    {
        const int roditeljId = 1;
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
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

            var alergije = validno
                ? new List<string> { "Mlijeko", new string('a', duzinaStavke) }
                : duzinaStavke == 101
                    ? new List<string> { new string('a', 101), "Mlijeko", " mlijeko " }
                    : new List<string> { "Mlijeko", " mlijeko " };
            var bolesti = validno
                ? new List<string> { "Astma", new string('b', duzinaStavke) }
                : duzinaStavke == 101
                    ? new List<string> { new string('b', 101), "Astma", " ASTMA " }
                    : new List<string> { "Astma", " ASTMA " };

            var model = new UnosPodatakaViewModel
            {
                DijeteId = dijeteId,
                ImePrezime = ime,
                DatumRodjenja = validno ? DateTime.Today.AddYears(-4) : DateTime.Today.AddMonths(-1),
                DodatnaNapomena = "Nova napomena",
                Alergije = alergije,
                Bolesti = bolesti
            };

            if (refaktor5)
                rezultat = await controller.UnosPodatakaRefaktor5(model);
            else if (refaktor4)
                rezultat = await controller.UnosPodatakaRefaktor4(model);
            else if (refaktor3)
                rezultat = await controller.UnosPodatakaRefaktor3(model);
            else if (refaktor2)
                rezultat = await controller.UnosPodatakaRefaktor2(model);
            else
                rezultat = refaktor1
                    ? await controller.UnosPodatakaRefaktor1(model)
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
            greske,
            sacuvano.ImePrezime,
            sacuvano.DodatnaNapomena,
            sacuvano.Alergije.Select(alergija => alergija.Naziv).OrderBy(naziv => naziv).ToArray(),
            sacuvano.Bolesti.Select(bolest => bolest.Naziv).OrderBy(naziv => naziv).ToArray());
    }

    private sealed record RezultatUnosa(
        string Rezultat,
        string[] Greske,
        string Ime,
        string Napomena,
        string[] Alergije,
        string[] Bolesti);
}
