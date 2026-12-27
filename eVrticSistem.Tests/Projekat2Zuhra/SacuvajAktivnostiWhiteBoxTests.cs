using System;
using System.Threading.Tasks;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using EVrtic.Tests.Belma;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EVrtic.Tests.Projekat2.Clan4;

[TestClass]
public class SacuvajAktivnostiWhiteBoxTests
{
    private const int DijeteId = 101;
    private const string Datum = "2026-11-18";

    private ApplicationDbContext _db = null!;
    protected DnevniIzvjestajController _kontroler = null!;

    [TestInitialize]
    public void Priprema() => _db = BelmaTestPomocne.NoviKontekst();

    [TestCleanup]
    public void Ciscenje() => _db.Dispose();

    // ─── Pomoćne metode ──────────────────────────────────────────────

    private static Korisnik PrijavljeniKorisnik() => new Odgajatelj { Id = 81, ImePrezime = "Test Odgajatelj" };

    private void NapraviKontroler(Korisnik? korisnik) =>
        _kontroler = BelmaTestPomocne.PripremiKontroler(new DnevniIzvjestajController(
            _db, BelmaTestPomocne.KorisnickiMenadzer(korisnik).Object));

    private void PripremiDozvoljenUnos(DateTime? dan = null)
    {
        BelmaTestPomocne.DodajOdgajateljaIGrupu(_db);
        BelmaTestPomocne.DodajDijete(_db, DijeteId);
        BelmaTestPomocne.DodajDogadjaj(_db, DijeteId, TipDogadjaja.DOLAZAK,
            (dan ?? BelmaTestPomocne.Datum).AddHours(8));
        NapraviKontroler(PrijavljeniKorisnik());
    }

    protected virtual Task<IActionResult> Sacuvaj(
        string? ps = null, string? pm = null, string? ks = null, string? km = null,
        string datum = Datum, string? dorucak = "Kasa", string? statusDorucka = "0",
        string? rucak = "Supa", string? statusRucka = "0", string? napomena = "Napomena") =>
        _kontroler.SacuvajAktivnosti(DijeteId, datum, dorucak, statusDorucka,
            rucak, statusRucka, ps, pm, ks, km, napomena);

    private async Task ProvjeriOdbijeno(IActionResult rezultat, string dioPoruke)
    {
        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual("EvidencijaAktivnosti", redirect.ActionName);
        StringAssert.Contains((string)_kontroler.TempData["Greska"]!, dioPoruke);
        Assert.AreEqual(0, await _db.DnevniIzvjestaji.CountAsync());
    }

    // ─── Pristup i dozvole ───────────────────────────────────────────

    // Tehnika: Basis Path / Branch Coverage (P1 = True)
    // Slučaj: korisnik nije prijavljen.
    [TestMethod]
    public async Task BezKorisnika_VracaUnauthorized()
    {
        NapraviKontroler(null);
        Assert.IsInstanceOfType<UnauthorizedResult>(await Sacuvaj());
    }

    // Tehnika: Basis Path / Branch Coverage (P2 = True)
    // Slučaj: prijavljeni korisnik nije odgajatelj.
    [TestMethod]
    public async Task NijeOdgajatelj_VracaForbid()
    {
        NapraviKontroler(PrijavljeniKorisnik());
        Assert.IsInstanceOfType<ForbidResult>(await Sacuvaj());
    }

    // Tehnika: Basis Path / Branch Coverage (P4 = True)
    // Slučaj: dijete ne postoji u grupi odgajatelja.
    [TestMethod]
    public async Task DijeteNijeUGrupi_VracaNotFound()
    {
        BelmaTestPomocne.DodajOdgajateljaIGrupu(_db);
        NapraviKontroler(PrijavljeniKorisnik());
        Assert.IsInstanceOfType<NotFoundResult>(await Sacuvaj());
    }

    // Tehnika: Basis Path / Branch Coverage (P5 = True)
    // Slučaj: dolazak djeteta nije evidentiran.
    [TestMethod]
    public async Task BezDolaska_OdbijaUnos()
    {
        BelmaTestPomocne.DodajOdgajateljaIGrupu(_db);
        BelmaTestPomocne.DodajDijete(_db, DijeteId);
        NapraviKontroler(PrijavljeniKorisnik());
        await ProvjeriOdbijeno(await Sacuvaj(), "dolazak");
    }

    // Tehnika: Branch Coverage (P5 = True, drugi razlog)
    // Slučaj: odlazak je već evidentiran.
    [TestMethod]
    public async Task NakonOdlaska_OdbijaUnos()
    {
        PripremiDozvoljenUnos();
        BelmaTestPomocne.DodajDogadjaj(_db, DijeteId, TipDogadjaja.ODLAZAK,
            BelmaTestPomocne.Datum.AddHours(15));
        await ProvjeriOdbijeno(await Sacuvaj(), "zaključane");
    }

    // Tehnika: Branch Coverage (P3 = True), Data-flow (odabraniDatum)
    // Slučaj: neispravan datum zamjenjuje se današnjim.
    [TestMethod]
    public async Task NeispravanDatum_KoristiDanasnji()
    {
        PripremiDozvoljenUnos(DateTime.Today);
        await Sacuvaj(datum: "nije-datum");
        var izvjestaj = await _db.DnevniIzvjestaji.SingleAsync();
        Assert.AreEqual(DateTime.Today, izvjestaj.Datum);
    }

    // ─── Spavanje ────────────────────────────────────────────────────

    // Tehnika: Loop Testing (2 iteracije bez pogotka), MC/DC (P6 = False),
    //          Branch Coverage (P11 = True, P12 = False)
    // Slučaj: nije uneseno ni početno ni krajnje vrijeme.
    [TestMethod]
    [DataRow(null, null)]
    [DataRow("", "  ")]
    public async Task BezSpavanja_KreiraIzvjestajSaNulaMinuta(string? sati, string? minute)
    {
        PripremiDozvoljenUnos();
        await Sacuvaj(sati, minute, sati, minute);
        var izvjestaj = await _db.DnevniIzvjestaji.SingleAsync();
        Assert.AreEqual(0, izvjestaj.SpavanjeMinuta);
        Assert.IsNull(izvjestaj.VrijemeDolaska);
        Assert.IsNull(izvjestaj.VrijemeOdlaska);
    }

    // Tehnika: MC/DC (P6 i P7), Loop Testing (izlaz u 1. ili 2. iteraciji)
    // Slučaj: unesen je samo dio početka ili samo dio kraja.
    [TestMethod]
    [DataRow("09", null, null, null)]
    [DataRow(null, "30", null, null)]
    [DataRow(null, null, "10", null)]
    [DataRow(null, null, null, "30")]
    public async Task SamoJednaStranaSpavanja_OdbijaUnos(
        string? ps, string? pm, string? ks, string? km)
    {
        PripremiDozvoljenUnos();
        await ProvjeriOdbijeno(await Sacuvaj(ps, pm, ks, km), "i početak i kraj");
    }

    // Tehnika: Condition Coverage, MC/DC (P8 i uslovi u TryParseVrijeme)
    // Slučaj: svaki uslov formata pojedinačno je neispunjen.
    [TestMethod]
    [DataRow("aa", "00", "10", "00")]
    [DataRow("09", "bb", "10", "00")]
    [DataRow("-1", "00", "10", "00")]
    [DataRow("24", "00", "10", "00")]
    [DataRow("09", "-1", "10", "00")]
    [DataRow("09", "60", "10", "00")]
    [DataRow("09", "00", "aa", "00")]
    public async Task NeispravanFormat_OdbijaUnos(string ps, string pm, string ks, string km)
    {
        PripremiDozvoljenUnos();
        await ProvjeriOdbijeno(await Sacuvaj(ps, pm, ks, km), "nije ispravno");
    }

    // Tehnika: MC/DC (P9, četiri uslova), granične vrijednosti
    // Slučaj: tačno jedan uslov raspona je True.
    [TestMethod]
    [DataRow("07", "59", "09", "00")]
    [DataRow("16", "01", "15", "00")]
    [DataRow("09", "00", "07", "59")]
    [DataRow("09", "00", "16", "01")]
    public async Task VanRaspona_OdbijaUnos(string ps, string pm, string ks, string km)
    {
        PripremiDozvoljenUnos();
        await ProvjeriOdbijeno(await Sacuvaj(ps, pm, ks, km), "između");
    }

    // Tehnika: Branch Coverage (P10 = True), granična vrijednost
    // Slučaj: kraj je jednak početku ili prije njega.
    [TestMethod]
    [DataRow("10", "00", "10", "00")]
    [DataRow("10", "00", "09", "59")]
    public async Task KrajNijePoslijePocetka_OdbijaUnos(string ps, string pm, string ks, string km)
    {
        PripremiDozvoljenUnos();
        await ProvjeriOdbijeno(await Sacuvaj(ps, pm, ks, km), "poslije početka");
    }

    // Tehnika: Basis Path (P6-P10 uspješan put, P12 = True), Data-flow
    // Slučaj: ispravna vremena, uključujući granice 08:00 i 16:00.
    [TestMethod]
    [DataRow("09", "00", "10", "30", 90)]
    [DataRow("08", "00", "16", "00", 480)]
    public async Task IspravnoSpavanje_RacunaMinute(
        string ps, string pm, string ks, string km, int ocekivano)
    {
        PripremiDozvoljenUnos();
        await Sacuvaj(ps, pm, ks, km);
        var izvjestaj = await _db.DnevniIzvjestaji.SingleAsync();
        Assert.AreEqual(ocekivano, izvjestaj.SpavanjeMinuta);
        Assert.AreEqual(new TimeSpan(int.Parse(ps), int.Parse(pm), 0), izvjestaj.VrijemeDolaska);
        Assert.AreEqual(new TimeSpan(int.Parse(ks), int.Parse(km), 0), izvjestaj.VrijemeOdlaska);
    }

    // ─── Izvještaj i obroci ──────────────────────────────────────────

    // Tehnika: Basis Path / Branch Coverage (P11 = False), Data-flow
    // Slučaj: ponovni unos ažurira postojeći izvještaj bez duplikata.
    [TestMethod]
    public async Task PonovljeniUnos_AzuriraBezDuplikata()
    {
        PripremiDozvoljenUnos();
        await Sacuvaj(dorucak: "Kasa");
        var prvi = await _db.DnevniIzvjestaji.SingleAsync();
        var id = prvi.Id;
        var kreiran = prvi.DatumKreiranja;

        await Sacuvaj(dorucak: "Palenta");

        var drugi = await _db.DnevniIzvjestaji.SingleAsync();
        Assert.AreEqual(id, drugi.Id);
        Assert.AreEqual(kreiran, drugi.DatumKreiranja);
        Assert.AreEqual("Palenta", drugi.Dorucak);
    }

    // Tehnika: Condition Coverage (ParseStatus)
    // Slučaj: status nije broj, nije definisan ili je ispravan.
    [TestMethod]
    [DataRow("abc", StatusObroka.NIJE_POJEDENO)]
    [DataRow("99", StatusObroka.NIJE_POJEDENO)]
    [DataRow(null, StatusObroka.NIJE_POJEDENO)]
    [DataRow("POTPUNO", StatusObroka.POTPUNO_POJEDENO)]
    public async Task StatusObroka_SeParsira(string? unos, StatusObroka ocekivani)
    {
        PripremiDozvoljenUnos();
        if (unos == "POTPUNO") unos = ((int)StatusObroka.POTPUNO_POJEDENO).ToString();
        await Sacuvaj(statusDorucka: unos, statusRucka: unos);
        var izvjestaj = await _db.DnevniIzvjestaji.SingleAsync();
        Assert.AreEqual(ocekivani, izvjestaj.StatusDorucka);
        Assert.AreEqual(ocekivani, izvjestaj.StatusRucka);
    }

    // Tehnika: Branch Coverage (operatori ??)
    // Slučaj: tekstualna polja su null.
    [TestMethod]
    public async Task NullTekstovi_SpremajuPrazanString()
    {
        PripremiDozvoljenUnos();
        await Sacuvaj(dorucak: null, rucak: null, napomena: null);
        var izvjestaj = await _db.DnevniIzvjestaji.SingleAsync();
        Assert.AreEqual(string.Empty, izvjestaj.Dorucak);
        Assert.AreEqual(string.Empty, izvjestaj.Rucak);
        Assert.AreEqual(string.Empty, izvjestaj.NapomenaAktivnosti);
    }
}

// Isti white-box scenariji za verziju 1 (code tuning 1).
[TestClass]
public class SacuvajAktivnosti1Tests : SacuvajAktivnostiWhiteBoxTests
{
    protected override Task<IActionResult> Sacuvaj(
        string? ps = null, string? pm = null, string? ks = null, string? km = null,
        string datum = "2026-11-18", string? dorucak = "Kasa", string? statusDorucka = "0",
        string? rucak = "Supa", string? statusRucka = "0", string? napomena = "Napomena") =>
        _kontroler.SacuvajAktivnosti1(101, datum, dorucak, statusDorucka,
            rucak, statusRucka, ps, pm, ks, km, napomena);
}

// Isti white-box scenariji za verziju 2 (code tuning 2).
[TestClass]
public class SacuvajAktivnosti2Tests : SacuvajAktivnostiWhiteBoxTests
{
    protected override Task<IActionResult> Sacuvaj(
        string? ps = null, string? pm = null, string? ks = null, string? km = null,
        string datum = "2026-11-18", string? dorucak = "Kasa", string? statusDorucka = "0",
        string? rucak = "Supa", string? statusRucka = "0", string? napomena = "Napomena") =>
        _kontroler.SacuvajAktivnosti2(101, datum, dorucak, statusDorucka,
            rucak, statusRucka, ps, pm, ks, km, napomena);
}

// Isti white-box scenariji za verziju 3 (code tuning 3).
[TestClass]
public class SacuvajAktivnosti3Tests : SacuvajAktivnostiWhiteBoxTests
{
    protected override Task<IActionResult> Sacuvaj(
        string? ps = null, string? pm = null, string? ks = null, string? km = null,
        string datum = "2026-11-18", string? dorucak = "Kasa", string? statusDorucka = "0",
        string? rucak = "Supa", string? statusRucka = "0", string? napomena = "Napomena") =>
        _kontroler.SacuvajAktivnosti3(101, datum, dorucak, statusDorucka,
            rucak, statusRucka, ps, pm, ks, km, napomena);
}

// Isti white-box scenariji za refaktorisanu verziju.
[TestClass]
public class SacuvajAktivnostiRefaktorisanaTests : SacuvajAktivnostiWhiteBoxTests
{
    protected override Task<IActionResult> Sacuvaj(
        string? ps = null, string? pm = null, string? ks = null, string? km = null,
        string datum = "2026-11-18", string? dorucak = "Kasa", string? statusDorucka = "0",
        string? rucak = "Supa", string? statusRucka = "0", string? napomena = "Napomena") =>
        _kontroler.SacuvajAktivnostiRefaktorisana(101, datum, dorucak, statusDorucka,
            rucak, statusRucka, ps, pm, ks, km, napomena);
}
