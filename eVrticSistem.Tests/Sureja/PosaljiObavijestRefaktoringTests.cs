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
public class PosaljiObavijestRefaktoringTests
{
    private ApplicationDbContext _context = null!;
    private Mock<UserManager<Korisnik>> _userManager = null!;
    private Mock<IEmailService> _emailService = null!;
    private ObavijestRefaktoringController _controller = null!;

    [TestInitialize]
    public void Priprema()
    {
        // Svaki test dobija zasebnu bazu u memoriji.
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

        _controller = new ObavijestRefaktoringController(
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

    // T01 – Pokrivenost odluke: korisnik == null je true.
    // Očekujemo Unauthorized bez spremanja i slanja.
    [TestMethod]
    public async Task PosaljiObavijest_KorisnikNePostoji_VracaUnauthorized()
    {
        // Arrange
        PrijaviKorisnika(null);

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(
            new PosaljiObavijestInputModel());

        // Assert
        Assert.IsInstanceOfType<UnauthorizedResult>(rezultat);
        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());
        _emailService.VerifyNoOtherCalls();
    }

    // T02 – Korisnik postoji, ali odgajatelj nije pronađen.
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
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(
            new PosaljiObavijestInputModel());

        // Assert
        Assert.IsInstanceOfType<ForbidResult>(rezultat);
        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());
        _emailService.VerifyNoOtherCalls();
    }

    // T03 – Prima == "svi"; prva foreach petlja ima dva prolaza.
    // Druga petlja se preskače jer e-mail nije odabran.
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
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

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
            ProvjeriZapis(
                obavijest,
                input,
                odgajatelj.Id,
                KanalSlanja.APLIKACIJA);
        }

        Assert.AreEqual(
            obavijesti[0].DatumKreiranja,
            obavijesti[1].DatumKreiranja);

        ProvjeriUspjehBezEmaila();
    }

    // T04 – Uspješan TryParse i vlastita grupa.
    // Provjeravamo uklanjanje duplikata i uslove LINQ upita:
    // druga grupa i dijete bez roditelja ne daju primaoce.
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
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(2, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { 2, 3 },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        foreach (var obavijest in obavijesti)
        {
            ProvjeriZapis(
                obavijest,
                input,
                odgajatelj.Id,
                KanalSlanja.APLIKACIJA);
        }

        ProvjeriUspjehBezEmaila();
    }

    // T05 – TryParse vraća false.
    // Rezervni izbor primalaca se ne smije aktivirati.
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
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        await ProvjeriDaNemaPrimalaca(rezultat);
    }

    // T06 – TryParse je uspješan, ali grupa je tuđa.
    // Očekujemo izlaz bez spremanja i slanja.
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
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        await ProvjeriDaNemaPrimalaca(rezultat);
    }

    // T07 – Prima je null: prvi uslov else if je false.
    // T08 – Prima je "drugo": prvi uslov je true, drugi false.
    // Provjeravamo rezervni izbor, duplikate i LINQ uslove.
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

        // Isti roditelj u dvije vlastite grupe.
        DodajDijete(101, 10, 3);
        DodajDijete(102, 11, 3);

        // Drugi roditelj iz vlastite grupe.
        DodajDijete(103, 11, 4);

        // Isključeni zapisi: tuđa grupa, bez grupe, bez roditelja.
        DodajDijete(104, 20, 5);
        DodajDijete(105, null, 6);
        DodajDijete(106, 10, null);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz(prima);

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(2, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { 3, 4 },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        foreach (var obavijest in obavijesti)
        {
            ProvjeriZapis(
                obavijest,
                input,
                odgajatelj.Id,
                KanalSlanja.APLIKACIJA);
        }

        ProvjeriUspjehBezEmaila();
    }

    // T09 – Prazna lista primalaca.
    // Metoda završava prije ulaska u obje petlje.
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
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        await ProvjeriDaNemaPrimalaca(rezultat);
    }

    // T10–T11 – E-mail uključen; aplikacija true i false.
    // Pokrivamo oba ishoda drugog uslova izbora kanala.
    // Obje petlje imaju jedan prolaz; SendAsync vraća true.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task PosaljiObavijest_EmailUspjesan_SpremaEmailKanal(
        bool putemAplikacije)
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        var roditelj = DodajRoditelja(2, "roditelj@example.com");

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.PutemEmaila = true;
        input.PutemAplikacije = putemAplikacije;

        var subject = $"[eVrtić] {input.Naslov}";

        var body =
            $"Poštovani roditelju {roditelj.ImePrezime},\n\n" +
            $"{input.Poruka}\n\n" +
            $"Lijep pozdrav,\n" +
            $"{odgajatelj.ImePrezime}\n" +
            $"— Vaš odgajatelj u eVrtiću";

        _emailService
            .Setup(s => s.SendAsync(
                roditelj.Email!,
                subject,
                body))
            .ReturnsAsync(true);

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(1, obavijesti);
        Assert.AreEqual(roditelj.Id, obavijesti[0].RoditeljId);

        ProvjeriZapis(
            obavijesti[0],
            input,
            odgajatelj.Id,
            KanalSlanja.EMAIL);

        Assert.AreEqual(
            "Obavijest poslana. Email dostavljen na 1 adresa.",
            _controller.TempData["Uspjeh"]);

        _emailService.Verify(
            s => s.SendAsync(roditelj.Email!, subject, body),
            Times.Once);

        _emailService.VerifyNoOtherCalls();
    }

    // T12 – SendAsync vraća false.
    // Provjeravamo postojeće ponašanje: zapis ostaje POSLANA,
    // a poruka prijavljuje da nijedan e-mail nije uspio.
    [TestMethod]
    public async Task PosaljiObavijest_EmailNeuspjesan_PrikazujeNeuspjeh()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        var roditelj = DodajRoditelja(2, "roditelj@example.com");

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.PutemEmaila = true;

        _emailService
            .Setup(s => s.SendAsync(
                roditelj.Email!,
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(1, obavijesti);
        Assert.AreEqual(roditelj.Id, obavijesti[0].RoditeljId);

        ProvjeriZapis(
            obavijesti[0],
            input,
            odgajatelj.Id,
            KanalSlanja.EMAIL);

        ProvjeriPorukuNeuspjelogEmaila();

        _emailService.Verify(
            s => s.SendAsync(
                roditelj.Email!,
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Once);

        _emailService.VerifyNoOtherCalls();
    }

    // T13–T15 – E-mail je null, prazan ili samo razmaci.
    // Pokrivamo true granu IsNullOrWhiteSpace i continue.
    // Obavijest se sprema, ali se servis ne poziva.
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public async Task PosaljiObavijest_PrazanEmail_PreskaceSlanje(
        string? email)
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        DodajRoditelja(2, email);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.PutemEmaila = true;

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(1, obavijesti);
        Assert.AreEqual(2, obavijesti[0].RoditeljId);

        ProvjeriZapis(
            obavijesti[0],
            input,
            odgajatelj.Id,
            KanalSlanja.EMAIL);

        ProvjeriPorukuNeuspjelogEmaila();
        _emailService.VerifyNoOtherCalls();
    }

    // T16 – Obje petlje imaju tri prolaza.
    // Jedan uspjeh, jedan neuspjeh i jedna prazna adresa.
    // Očekujemo tri zapisa, dva poziva servisa i tačne brojače.
    [TestMethod]
    public async Task PosaljiObavijest_MijesaniIshodi_PrikazujeTacneBrojace()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);

        DodajRoditelja(2, "uspjeh@example.com");
        DodajRoditelja(3, "neuspjeh@example.com");
        DodajRoditelja(4, "   ");

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.PutemEmaila = true;

        _emailService
            .Setup(s => s.SendAsync(
                "uspjeh@example.com",
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(true);

        _emailService
            .Setup(s => s.SendAsync(
                "neuspjeh@example.com",
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(3, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { 2, 3, 4 },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        foreach (var obavijest in obavijesti)
        {
            ProvjeriZapis(
                obavijest,
                input,
                odgajatelj.Id,
                KanalSlanja.EMAIL);
        }

        Assert.AreEqual(
            obavijesti[0].DatumKreiranja,
            obavijesti[1].DatumKreiranja);

        Assert.AreEqual(
            obavijesti[0].DatumKreiranja,
            obavijesti[2].DatumKreiranja);

        Assert.AreEqual(
            "Obavijest poslana. Email dostavljen na 1 adresa." +
            " (2 adresa nije bilo moguće obavijestiti emailom.)",
            _controller.TempData["Uspjeh"]);

        _emailService.Verify(
            s => s.SendAsync(
                "uspjeh@example.com",
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Once);

        _emailService.Verify(
            s => s.SendAsync(
                "neuspjeh@example.com",
                It.IsAny<string>(),
                It.IsAny<string>()),
            Times.Once);

        _emailService.VerifyNoOtherCalls();
    }

    // T17–T20 – Pokrivenost oba ishoda operatora ??.
    // Null se zamjenjuje praznim tekstom; postojeći tekst se čuva.
    // Prazan string ostaje prazan string.
    [TestMethod]
    [DataRow(null, null)]
    [DataRow(null, "Poruka")]
    [DataRow("Naslov", null)]
    [DataRow("", "")]
    public async Task PosaljiObavijest_NullIliPrazanTekst_SpremaOcekivaneVrijednosti(
        string? naslov,
        string? poruka)
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        DodajRoditelja(2);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.Naslov = naslov;
        input.Poruka = poruka;

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(1, obavijesti);

        var ocekivaniNaslov = naslov is null ? string.Empty : naslov;
        var ocekivanaPoruka = poruka is null ? string.Empty : poruka;

        Assert.AreEqual(ocekivaniNaslov, obavijesti[0].Naslov);
        Assert.AreEqual(ocekivanaPoruka, obavijesti[0].Sadrzaj);
        Assert.AreEqual(2, obavijesti[0].RoditeljId);

        Assert.AreEqual(
            KanalSlanja.APLIKACIJA,
            obavijesti[0].KanalSlanja);

        ProvjeriUspjehBezEmaila();
    }

    // T21 – Oba kanala su false.
    // Provjeravamo postojeće ponašanje metode:
    // ipak se sprema obavijest s kanalom APLIKACIJA.
    [TestMethod]
    public async Task PosaljiObavijest_ObaKanalaIskljucena_IpakSpremaAplikaciju()
    {
        // Arrange
        var odgajatelj = DodajOdgajatelja(1);
        DodajRoditelja(2);

        await _context.SaveChangesAsync();
        PrijaviKorisnika(odgajatelj);

        var input = NapraviUlaz("svi");
        input.PutemEmaila = false;
        input.PutemAplikacije = false;

        // Act
        var rezultat = await _controller.PosaljiObavijestRefaktorisano(input);

        // Assert
        ProvjeriPreusmjeravanje(rezultat);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(1, obavijesti);
        Assert.AreEqual(2, obavijesti[0].RoditeljId);

        ProvjeriZapis(
            obavijesti[0],
            input,
            odgajatelj.Id,
            KanalSlanja.APLIKACIJA);

        ProvjeriUspjehBezEmaila();
    }

    // Pomoćne metode za pripremu podataka i zajedničke provjere.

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

    private Roditelj DodajRoditelja(int id, string? email = null)
    {
        var roditelj = new Roditelj
        {
            Id = id,
            ImePrezime = $"Roditelj {id}",
            Email = email
        };

        _context.Roditelji.Add(roditelj);
        return roditelj;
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
            // Namjerni null omogućava testiranje postojeće grane.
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

    private static void ProvjeriZapis(
        Obavijest obavijest,
        PosaljiObavijestInputModel input,
        int odgajateljId,
        KanalSlanja kanal)
    {
        Assert.AreEqual(input.Naslov, obavijest.Naslov);
        Assert.AreEqual(input.Poruka, obavijest.Sadrzaj);
        Assert.AreEqual((int?)odgajateljId, obavijest.OdgajateljId);
        Assert.AreEqual(kanal, obavijest.KanalSlanja);

        Assert.AreEqual(
            StatusObavijesti.POSLANA,
            obavijest.StatusObavijesti);

        Assert.AreEqual(
            (DateTime?)obavijest.DatumKreiranja,
            obavijest.DatumSlanja);
    }

    private void ProvjeriUspjehBezEmaila()
    {
        Assert.AreEqual(
            "Obavijest uspješno poslana.",
            _controller.TempData["Uspjeh"]);

        Assert.IsFalse(_controller.TempData.ContainsKey("Greska"));

        _emailService.VerifyNoOtherCalls();
    }

    private void ProvjeriPorukuNeuspjelogEmaila()
    {
        Assert.AreEqual(
            "Obavijest poslana putem aplikacije." +
            " (Email slanje nije uspjelo ni za jednu adresu.)",
            _controller.TempData["Uspjeh"]);

        Assert.IsFalse(_controller.TempData.ContainsKey("Greska"));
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
