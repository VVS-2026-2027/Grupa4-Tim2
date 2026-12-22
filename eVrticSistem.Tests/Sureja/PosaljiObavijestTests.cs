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
        // Svaki test koristi zasebnu bazu u memoriji.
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

    // T01 – Pokrivenost odluke: korisnik == null je true.
    // Očekujemo Unauthorized, bez spremanja i slanja e-maila.
    [TestMethod]
    public async Task PosaljiObavijest_KorisnikNePostoji_VracaUnauthorized()
    {
        // Arrange
        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync((Korisnik?)null);

        var input = new PosaljiObavijestInputModel();

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        Assert.IsInstanceOfType<UnauthorizedResult>(rezultat);
        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());

        _emailService.VerifyNoOtherCalls();
    }

    // T02 – Korisnik postoji, ali odgajatelj nije pronađen.
    // Očekujemo Forbid, bez spremanja i slanja e-maila.
    [TestMethod]
    public async Task PosaljiObavijest_OdgajateljNePostoji_VracaForbid()
    {
        // Arrange
        var korisnik = new Korisnik
        {
            Id = 1,
            ImePrezime = "Test Korisnik"
        };

        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(korisnik);

        var input = new PosaljiObavijestInputModel();

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        Assert.IsInstanceOfType<ForbidResult>(rezultat);
        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());

        _emailService.VerifyNoOtherCalls();
    }

    // T03 – Pokrivenost grane Prima == "svi".
    // Prva foreach petlja prolazi dva puta; e-mail je isključen.
    // Očekujemo po jednu obavijest za oba roditelja.
    [TestMethod]
    public async Task PosaljiObavijest_SviRoditelji_SpremaDvijeObavijesti()
    {
        // Arrange
        var odgajatelj = new Odgajatelj
        {
            Id = 1,
            ImePrezime = "Test Odgajatelj"
        };

        var roditelj1 = new Roditelj
        {
            Id = 2,
            ImePrezime = "Prvi Roditelj"
        };

        var roditelj2 = new Roditelj
        {
            Id = 3,
            ImePrezime = "Drugi Roditelj"
        };

        _context.Odgajatelji.Add(odgajatelj);
        _context.Roditelji.AddRange(roditelj1, roditelj2);

        await _context.SaveChangesAsync();

        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(odgajatelj);

        var input = new PosaljiObavijestInputModel
        {
            Prima = "svi",
            Naslov = "Roditeljski sastanak",
            Poruka = "Sastanak je u petak.",
            PutemAplikacije = true,
            PutemEmaila = false
        };

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

        Assert.AreEqual(
            "OdgajateljObavijesti",
            ((RedirectToActionResult)rezultat).ActionName);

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

        Assert.AreEqual(
            "Obavijest uspješno poslana.",
            _controller.TempData["Uspjeh"]);

        _emailService.VerifyNoOtherCalls();
    }

    // T04 – Pokrivenost grane "grupa:", uspješnog TryParse
    // i provjere da grupa pripada odgajatelju.
    // Dvoje djece ima istog roditelja: očekujemo samo jednu
    // obavijest za njega. Roditelj iz druge grupe se isključuje.
    [TestMethod]
    public async Task PosaljiObavijest_VlastitaGrupa_BiraRazliciteRoditelje()
    {
        // Arrange
        var odgajatelj = new Odgajatelj
        {
            Id = 1,
            ImePrezime = "Test Odgajatelj"
        };

        var mojaGrupa = new Grupa
        {
            Id = 10,
            ImeGrupe = "Leptirici",
            OdgajateljId = odgajatelj.Id,
            Odgajatelj = odgajatelj
        };

        var drugaGrupa = new Grupa
        {
            Id = 20,
            ImeGrupe = "Pcelice"
        };

        var roditelj1 = new Roditelj
        {
            Id = 2,
            ImePrezime = "Prvi Roditelj"
        };

        var roditelj2 = new Roditelj
        {
            Id = 3,
            ImePrezime = "Drugi Roditelj"
        };

        var roditeljDrugeGrupe = new Roditelj
        {
            Id = 4,
            ImePrezime = "Roditelj Druge Grupe"
        };

        odgajatelj.Grupe.Add(mojaGrupa);

        _context.Odgajatelji.Add(odgajatelj);
        _context.Grupe.AddRange(mojaGrupa, drugaGrupa);

        _context.Roditelji.AddRange(
            roditelj1,
            roditelj2,
            roditeljDrugeGrupe);

        _context.Djeca.AddRange(
            new Dijete
            {
                Id = 101,
                ImePrezime = "Prvo Dijete",
                IdentifikacioniKod = "DIJ00101",
                DatumRodjenja = new DateTime(2022, 1, 1),
                GrupaId = mojaGrupa.Id,
                RoditeljId = roditelj1.Id
            },
            new Dijete
            {
                Id = 102,
                ImePrezime = "Drugo Dijete",
                IdentifikacioniKod = "DIJ00102",
                DatumRodjenja = new DateTime(2023, 2, 1),
                GrupaId = mojaGrupa.Id,
                RoditeljId = roditelj1.Id
            },
            new Dijete
            {
                Id = 103,
                ImePrezime = "Trece Dijete",
                IdentifikacioniKod = "DIJ00103",
                DatumRodjenja = new DateTime(2022, 3, 1),
                GrupaId = mojaGrupa.Id,
                RoditeljId = roditelj2.Id
            },
            new Dijete
            {
                Id = 104,
                ImePrezime = "Dijete Druge Grupe",
                IdentifikacioniKod = "DIJ00104",
                DatumRodjenja = new DateTime(2022, 4, 1),
                GrupaId = drugaGrupa.Id,
                RoditeljId = roditeljDrugeGrupe.Id
            },
            new Dijete
            {
                Id = 105,
                ImePrezime = "Dijete Bez Roditelja",
                IdentifikacioniKod = "DIJ00105",
                DatumRodjenja = new DateTime(2022, 5, 1),
                GrupaId = mojaGrupa.Id,
                RoditeljId = null
            });

        await _context.SaveChangesAsync();

        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(odgajatelj);

        var input = new PosaljiObavijestInputModel
        {
            Prima = "grupa:10",
            Naslov = "Obavijest za grupu",
            Poruka = "Sutra je izlet.",
            PutemAplikacije = true,
            PutemEmaila = false
        };

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

        Assert.AreEqual(
            "OdgajateljObavijesti",
            ((RedirectToActionResult)rezultat).ActionName);

        var obavijesti = await _context.Obavijesti.ToListAsync();

        Assert.HasCount(2, obavijesti);

        CollectionAssert.AreEquivalent(
            new[] { roditelj1.Id, roditelj2.Id },
            obavijesti.Select(o => o.RoditeljId).ToArray());

        Assert.IsTrue(obavijesti.All(o =>
            o.Naslov == input.Naslov &&
            o.Sadrzaj == input.Poruka &&
            o.OdgajateljId == odgajatelj.Id &&
            o.KanalSlanja == KanalSlanja.APLIKACIJA &&
            o.StatusObavijesti == StatusObavijesti.POSLANA));

        Assert.AreEqual(
            "Obavijest uspješno poslana.",
            _controller.TempData["Uspjeh"]);

        _emailService.VerifyNoOtherCalls();
    }

    // T05 – Pokrivenost neuspješnog TryParse.
    // Prima = "grupa:abc" ne smije aktivirati rezervni izbor
    // primalaca, čak i kada postoje roditelji u vlastitoj grupi.
    [TestMethod]
    public async Task PosaljiObavijest_NeispravanIdGrupe_NeSpremaObavijesti()
    {
        // Arrange
        var odgajatelj = new Odgajatelj
        {
            Id = 1,
            ImePrezime = "Test Odgajatelj"
        };

        var grupa = new Grupa
        {
            Id = 10,
            ImeGrupe = "Leptirici",
            OdgajateljId = odgajatelj.Id,
            Odgajatelj = odgajatelj
        };

        var roditelj = new Roditelj
        {
            Id = 2,
            ImePrezime = "Test Roditelj"
        };

        odgajatelj.Grupe.Add(grupa);

        _context.Odgajatelji.Add(odgajatelj);
        _context.Grupe.Add(grupa);
        _context.Roditelji.Add(roditelj);

        _context.Djeca.Add(new Dijete
        {
            Id = 101,
            ImePrezime = "Test Dijete",
            IdentifikacioniKod = "DIJ00101",
            DatumRodjenja = new DateTime(2022, 1, 1),
            GrupaId = grupa.Id,
            RoditeljId = roditelj.Id
        });

        await _context.SaveChangesAsync();

        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(odgajatelj);

        var input = new PosaljiObavijestInputModel
        {
            Prima = "grupa:abc",
            Naslov = "Test",
            Poruka = "Test poruka",
            PutemEmaila = true
        };

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

        Assert.AreEqual(
            "OdgajateljObavijesti",
            ((RedirectToActionResult)rezultat).ActionName);

        Assert.AreEqual(0, await _context.Obavijesti.CountAsync());

        Assert.AreEqual(
            "Nema roditelja koji se mogu obavijestiti.",
            _controller.TempData["Greska"]);

        Assert.IsFalse(_controller.TempData.ContainsKey("Uspjeh"));

        _emailService.VerifyNoOtherCalls();
    }

    // T06 – ID grupe je ispravan, ali grupa pripada drugom
    // odgajatelju. Očekujemo prekid bez spremanja i slanja.
    [TestMethod]
    public async Task PosaljiObavijest_TudjaGrupa_NeSpremaObavijesti()
    {
        // Arrange
        var odgajatelj = new Odgajatelj
        {
            Id = 1,
            ImePrezime = "Prijavljeni Odgajatelj"
        };

        var drugiOdgajatelj = new Odgajatelj
        {
            Id = 2,
            ImePrezime = "Drugi Odgajatelj"
        };

        var mojaGrupa = new Grupa
        {
            Id = 10,
            ImeGrupe = "Leptirici",
            OdgajateljId = odgajatelj.Id,
            Odgajatelj = odgajatelj
        };

        var tudjaGrupa = new Grupa
        {
            Id = 20,
            ImeGrupe = "Pcelice",
            OdgajateljId = drugiOdgajatelj.Id,
            Odgajatelj = drugiOdgajatelj
        };

        var roditelj = new Roditelj
        {
            Id = 3,
            ImePrezime = "Roditelj Iz Tudje Grupe"
        };

        odgajatelj.Grupe.Add(mojaGrupa);
        drugiOdgajatelj.Grupe.Add(tudjaGrupa);

        _context.Odgajatelji.AddRange(
            odgajatelj,
            drugiOdgajatelj);

        _context.Grupe.AddRange(mojaGrupa, tudjaGrupa);
        _context.Roditelji.Add(roditelj);

        _context.Djeca.Add(new Dijete
        {
            Id = 101,
            ImePrezime = "Test Dijete",
            IdentifikacioniKod = "DIJ00101",
            DatumRodjenja = new DateTime(2022, 1, 1),
            GrupaId = tudjaGrupa.Id,
            RoditeljId = roditelj.Id
        });

        await _context.SaveChangesAsync();

        _userManager
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(odgajatelj);

        var input = new PosaljiObavijestInputModel
        {
            Prima = "grupa:20",
            Naslov = "Test",
            Poruka = "Test poruka",
            PutemEmaila = true
        };

        // Act
        var rezultat = await _controller.PosaljiObavijest(input);

        // Assert
        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);

        Assert.AreEqual(
            "OdgajateljObavijesti",
            ((RedirectToActionResult)rezultat).ActionName);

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