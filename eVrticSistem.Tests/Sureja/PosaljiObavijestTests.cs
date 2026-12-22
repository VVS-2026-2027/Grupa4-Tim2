using System;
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

        // TempData čuvamo u memoriji tokom testa.
        var tempDataProvider = new Mock<ITempDataProvider>();

        tempDataProvider
            .Setup(p => p.LoadTempData(It.IsAny<HttpContext>()))
            .Returns(() => new System.Collections.Generic
                .Dictionary<string, object>());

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

        var redirect = (RedirectToActionResult)rezultat;

        Assert.AreEqual(
            "OdgajateljObavijesti",
            redirect.ActionName);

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

    [TestCleanup]
    public void Ciscenje()
    {
        _controller?.Dispose();
        _userManager?.Object.Dispose();
        _context?.Dispose();
    }
}