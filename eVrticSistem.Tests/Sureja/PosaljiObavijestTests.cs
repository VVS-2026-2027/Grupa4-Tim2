using System;
using System.Collections.Generic;
using System.Linq;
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
public class PosaljiObavijestTests
{
    private ApplicationDbContext _context = null!;
    private Mock<UserManager<Korisnik>> _userManager = null!;
    private Mock<IEmailService> _emailService = null!;
    private ObavijestController _controller = null!;

    [TestInitialize]
    public void Priprema()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);

        var store = new Mock<IUserStore<Korisnik>>();

        _userManager = new Mock<UserManager<Korisnik>>(
            store.Object,
            null!, null!, null!, null!,
            null!, null!, null!, null!);

        _emailService = new Mock<IEmailService>(MockBehavior.Strict);

        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new Mock<ITempDataProvider>();

        tempDataProvider
            .Setup(p => p.LoadTempData(It.IsAny<HttpContext>()))
            .Returns(() => new Dictionary<string, object>());

        _controller = new ObavijestController(
            _context,
            _userManager.Object,
            _emailService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },
            TempData = new TempDataDictionary(
                httpContext,
                tempDataProvider.Object)
        };
    }

    // T01 – korisnik == null je true.
    // Očekujemo Unauthorized bez spremanja i slanja.
    [TestMethod]
    public async Task PosaljiObavijest_KorisnikNePostoji_VracaUnauthorized()
    {
        // Arrange
        PrijaviKorisnika(null);

        // Act
        var rezultat = await _controller.PosaljiObavijest(
            new PosaljiObavijestInputModel());

        // Assert
        Assert.IsInstanceOfType<UnauthorizedResult>(rezultat);
        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());
        _emailService.VerifyNoOtherCalls();
    }

    // T02 – Korisnik postoji, ali odgajatelj == null je true.
    // Očekujemo Forbid bez spremanja i slanja.
    [TestMethod]
    public async Task PosaljiObavijest_OdgajateljNePostoji_VracaForbid()
    {
        // Arrange
        PrijaviKorisnika(new Korisnik
        {
            Id = 1,
            ImePrezime = "Test Korisnik"
        });

        // Act
        var rezultat = await _controller.PosaljiObavijest(
            new PosaljiObavijestInputModel());

        // Assert
        Assert.IsInstanceOfType<ForbidResult>(rezultat);
        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());
        _emailService.VerifyNoOtherCalls();
    }

    // T03 – Prima == "svi"; prva foreach petlja ima dva prolaza.
    // Očekujemo dvije obavijesti, bez slanja e-maila.
    [TestMethod]
    public async Task PosaljiObavijest_SviRoditelji_SpremaDvijeObavijesti()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        DodajRoditelja(2);
        DodajRoditelja(3);
        await _context.SaveChangesAsync();

        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti
            .OrderBy(o => o.RoditeljId)
            .ToListAsync();

        Assert.HasCount(2, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { 2, 3 },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        foreach (var obavijest in obavijesti)
        {
            Assert.AreEqual(input.Naslov, obavijest.Naslov);
            Assert.AreEqual(input.Poruka, obavijest.Sadrzaj);
            Assert.AreEqual((int?)1, obavijest.OdgajateljId);

            Assert.AreEqual(
                KanalSlanja.APLIKACIJA,
                obavijest.KanalSlanja);

            Assert.AreEqual(
                StatusObavijesti.POSLANA,
                obavijest.StatusObavijesti);

            Assert.AreEqual(
                (DateTime?)obavijest.DatumKreiranja,
                obavijest.DatumSlanja);
        }

        Assert.AreEqual(
            obavijesti[0].DatumKreiranja,
            obavijesti[1].DatumKreiranja);

        ProvjeriUspjehBezEmaila();
    }

    // T04 – "grupa:", uspješan TryParse i vlastita grupa.
    // Roditelj dvoje djece dobija jednu obavijest.
    // Isključuju se druga grupa i dijete bez roditelja.
    [TestMethod]
    public async Task PosaljiObavijest_VlastitaGrupa_BiraRazliciteRoditelje()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);

        DodajGrupu(10, odgajatelj);
        DodajGrupu(20);

        DodajRoditelja(2);
        DodajRoditelja(3);
        DodajRoditelja(4);

        DodajDijete(101, 10, 2);
        DodajDijete(102, 10, 2);
        DodajDijete(103, 10, 3);
        DodajDijete(104, 20, 4);
        DodajDijete(105, 10, null);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("grupa:10");

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(2, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { 2, 3 },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        Assert.IsTrue(obavijesti.All(o =>
            o.Naslov == input.Naslov &&
            o.Sadrzaj == input.Poruka &&
            o.OdgajateljId == odgajatelj.Id &&
            o.KanalSlanja == KanalSlanja.APLIKACIJA &&
            o.StatusObavijesti == StatusObavijesti.POSLANA));

        ProvjeriUspjehBezEmaila();
    }

    // T05 – TryParse vraća false.
    // Ne smije se aktivirati rezervni izbor primalaca.
    [TestMethod]
    public async Task PosaljiObavijest_NeispravanIdGrupe_NeSpremaObavijesti()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        DodajGrupu(10, odgajatelj);
        DodajRoditelja(2);
        DodajDijete(101, 10, 2);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("grupa:abc");
        input.PutemEmaila = true;

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        await ProvjeriDaNemaPrimalaca(rezultat);
    }

    // T06 – TryParse je uspješan, ali grupa je tuđa.
    // Očekujemo prekid bez spremanja i slanja.
    [TestMethod]
    public async Task PosaljiObavijest_TudjaGrupa_NeSpremaObavijesti()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        var drugiOdgajatelj = DodajOdgajatelja(2);

        DodajGrupu(10, odgajatelj);
        DodajGrupu(20, drugiOdgajatelj);

        DodajRoditelja(3);
        DodajDijete(101, 20, 3);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("grupa:20");
        input.PutemEmaila = true;

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        await ProvjeriDaNemaPrimalaca(rezultat);
    }

    // T07 – Prima je null: prvi uslov složenog else if je false.
    // T08 – Prima je "drugo": prvi uslov je true, drugi false.
    // Oba slučaja aktiviraju rezervni izbor iz vlastitih grupa.
    // Podaci provjeravaju uslove LINQ upita i uklanjanje duplikata.
    [TestMethod]
    [DataRow(null)]
    [DataRow("drugo")]
    public async Task PosaljiObavijest_RezervniIzbor_BiraRoditeljeVlastitihGrupa(
        string? prima)
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        var drugiOdgajatelj = DodajOdgajatelja(2);

        DodajGrupu(10, odgajatelj);
        DodajGrupu(11, odgajatelj);
        DodajGrupu(20, drugiOdgajatelj);

        DodajRoditelja(3);
        DodajRoditelja(4);
        DodajRoditelja(5);
        DodajRoditelja(6);

        // Isti roditelj ima djecu u dvije vlastite grupe.
        DodajDijete(101, 10, 3);
        DodajDijete(102, 11, 3);

        // Drugi roditelj iz vlastite grupe.
        DodajDijete(103, 11, 4);

        // Ovi zapisi ne smiju dati primaoce.
        DodajDijete(104, 20, 5);
        DodajDijete(105, null, 6);
        DodajDijete(106, 10, null);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz(prima);

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(2, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { 3, 4 },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        Assert.IsTrue(obavijesti.All(o =>
            o.OdgajateljId == odgajatelj.Id &&
            o.Naslov == input.Naslov &&
            o.Sadrzaj == input.Poruka &&
            o.KanalSlanja == KanalSlanja.APLIKACIJA &&
            o.StatusObavijesti == StatusObavijesti.POSLANA));

        ProvjeriUspjehBezEmaila();
    }

    // T09 – Prima == "svi", ali upit vraća praznu listu.
    // Očekujemo poruku o grešci i izlaz prije obje petlje.
    [TestMethod]
    public async Task PosaljiObavijest_NemaRoditelja_VracaPorukuOGresci()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.PutemEmaila = true;

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        await ProvjeriDaNemaPrimalaca(rezultat);
    }

    // Pomoćne metode služe za pripremu podataka i zajedničke provjere.

    private void PrijaviKorisnika(Korisnik? korisnik)
    {
        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(korisnik);
    }

    private Odgajatelj DodajOdgajatelja(int id)
    {
        var odgajatelj = new Odgajatelj
        {
            Id = id,
            ImePrezime = $"Odgajatelj {id}"
        };

        _context.Odgajatelji.Add(odgajatelj);
        return odgajatelj;
    }

    private void DodajRoditelja(int id)
    {
        _context.Roditelji.Add(new Roditelj
        {
            Id = id,
            ImePrezime = $"Roditelj {id}"
        });
    }

    private void DodajGrupu(int id, Odgajatelj? odgajatelj = null)
    {
        var grupa = new Grupa
        {
            Id = id,
            ImeGrupe = $"Grupa {id}",
            OdgajateljId = odgajatelj?.Id,
            Odgajatelj = odgajatelj
        };

        if (odgajatelj != null)
        {
            odgajatelj.Grupe.Add(grupa);
        }

        _context.Grupe.Add(grupa);
    }

    private void DodajDijete(int id, int? grupaId, int? roditeljId)
    {
        _context.Djeca.Add(new Dijete
        {
            Id = id,
            ImePrezime = $"Dijete {id}",
            IdentifikacioniKod = $"D{id:D7}",
            DatumRodjenja = new DateTime(2022, 1, 1),
            GrupaId = grupaId,
            RoditeljId = roditeljId
        });
    }

    private static PosaljiObavijestInputModel NapraviUlaz(string? prima)
    {
        return new PosaljiObavijestInputModel
        {
            // Namjerno dopuštamo null radi provjere postojeće grane.
            Prima = prima!,
            Naslov = "Test obavijest",
            Poruka = "Test poruka",
            PutemAplikacije = true,
            PutemEmaila = false
        };
    }

    private static void ProvjeriPreusmjeravanje(IActionResult rezultat)
    {
        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

        Assert.AreEqual(
            "OdgajateljObavijesti",
            ((RedirectToActionResult)rezultat).ActionName);
    }

    private void ProvjeriUspjehBezEmaila()
    {
        Assert.AreEqual(
            "Obavijest uspješno poslana.",
            _controller.TempData["Uspjeh"]);

        Assert.IsFalse(_controller.TempData.ContainsKey("Greska"));

        _emailService.VerifyNoOtherCalls();
    }

    private async Task ProvjeriDaNemaPrimalaca(IActionResult rezultat)
    {
        ProvjeriPreusmjeravanje(rezultat);

        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());

        Assert.AreEqual(
            "Nema roditelja koji se mogu obavijestiti.",
            _controller.TempData["Greska"]);

        Assert.IsFalse(_controller.TempData.ContainsKey("Uspjeh"));

        _emailService.VerifyNoOtherCalls();
    }

    [TestCleanup]
    public void Ciscenje()
    {
        _controller?.Dispose();
        _userManager?.Object.Dispose();
        _context?.Dispose();
    }
}