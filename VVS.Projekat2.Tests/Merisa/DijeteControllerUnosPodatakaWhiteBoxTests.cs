using System.Security.Claims;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace VVS.Projekat2.Tests.Merisa;


[TestClass]
public class DijeteControllerUnosPodatakaWhiteBoxTests
{
    private ApplicationDbContext _baza = null!;
    private Mock<UserManager<Korisnik>> _upraviteljKorisnika = null!;
    private DijeteController _kontroler = null!;

    [TestInitialize]
    public void PripremiKontroler()
    {
        var opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _baza = new ApplicationDbContext(opcije);
        _upraviteljKorisnika = new Mock<UserManager<Korisnik>>(
            Mock.Of<IUserStore<Korisnik>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        _kontroler = new DijeteController(_baza, _upraviteljKorisnika.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        _kontroler.TempData = new TempDataDictionary(
            _kontroler.HttpContext, Mock.Of<ITempDataProvider>());
    }

    [TestCleanup]
    public void OcistiBazu() => _baza.Dispose();

    private void PrijaviKorisnika(int id)
    {
        _upraviteljKorisnika
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(new Korisnik { Id = id });
    }

    private void NemaPrijavljenogKorisnika()
    {
        _upraviteljKorisnika
            .Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync((Korisnik?)null);
    }

    private async Task<Dijete> DodajDijete(
        string ime = "Amar Hadžić", int? roditeljId = 1,
        DateTime? datumRodjenja = null, string napomena = "Postojeća napomena")
    {
        var dijete = new Dijete
        {
            ImePrezime = ime,
            IdentifikacioniKod = Guid.NewGuid().ToString("N")[..8],
            DatumRodjenja = datumRodjenja ?? DateTime.Today.AddYears(-4),
            DodatnaNapomena = napomena,
            RoditeljId = roditeljId,
            Aktivno = true
        };
        _baza.Djeca.Add(dijete);
        await _baza.SaveChangesAsync();
        return dijete;
    }

    private static UnosPodatakaViewModel NapraviModel(int dijeteId) => new()
    {
        DijeteId = dijeteId,
        ImePrezime = "Amar Hadžić",
        DatumRodjenja = DateTime.Today.AddYears(-4),
        DodatnaNapomena = "Nova napomena",
        Alergije = new List<string> { "Kikiriki" },
        Bolesti = new List<string> { "Astma" }
    };

    private async Task DodajZdravstvenePodatke(Dijete dijete)
    {
        _baza.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijete.Id, Naziv = "Stara alergija" });
        _baza.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijete.Id, Naziv = "Stara bolest" });
        await _baza.SaveChangesAsync();
    }

    // White-box: Branch/Decision Coverage i Basis Path Testing — neautentifikovani korisnik prati putanju Challenge.
    [TestMethod]
    public async Task UnosPodataka_NijePrijavljen_VracaChallenge()
    {
        NemaPrijavljenogKorisnika();

        var rezultat = await _kontroler.UnosPodataka(NapraviModel(1));

        Assert.IsInstanceOfType<ChallengeResult>(rezultat);
    }

    // White-box: Branch/Decision Coverage i Basis Path Testing — prijavljen roditelj ne posjeduje dijete, pa se vraća Forbid.
    [TestMethod]
    public async Task UnosPodataka_TudjeDijete_VracaForbid()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete(roditeljId: 2);

        var rezultat = await _kontroler.UnosPodataka(NapraviModel(dijete.Id));

        Assert.IsInstanceOfType<ForbidResult>(rezultat);
    }

    // White-box: Statement/Line, Branch/Decision, Basis Path i Data-flow — validno ime i datum prolaze validaciju i upisuju se.
    [TestMethod]
    public async Task UnosPodataka_ValidnoImeISviPodaci_SpremaPodatke()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete(ime: string.Empty);
        var model = NapraviModel(dijete.Id);

        var rezultat = await _kontroler.UnosPodataka(model);

        var preusmjeravanje = Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual("RoditeljHome", preusmjeravanje.ActionName);
        var spremljeno = await _baza.Djeca
            .Include(d => d.Alergije).Include(d => d.Bolesti)
            .SingleAsync(d => d.Id == dijete.Id);
        Assert.AreEqual("Amar Hadžić", spremljeno.ImePrezime);
        Assert.AreEqual(model.DatumRodjenja, spremljeno.DatumRodjenja);
        Assert.AreEqual("Nova napomena", spremljeno.DodatnaNapomena);
        Assert.AreEqual("Kikiriki", spremljeno.Alergije.Single().Naziv);
        Assert.AreEqual("Astma", spremljeno.Bolesti.Single().Naziv);
    }

    // White-box: Data-flow i Statement/Line Coverage — razmaci imena i napomene se normalizuju prije upotrebe i upisa.
    [TestMethod]
    public async Task UnosPodataka_RazmaciUImenuINapomeni_SpremaNormalizovaneVrijednosti()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.ImePrezime = "  Amar    Hadžić  ";
        model.DodatnaNapomena = "  Nova napomena  ";

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        var spremljeno = await _baza.Djeca.SingleAsync(d => d.Id == dijete.Id);
        Assert.AreEqual("Amar Hadžić", spremljeno.ImePrezime);
        Assert.AreEqual("Nova napomena", spremljeno.DodatnaNapomena);
    }

    // White-box: Condition Coverage i MC/DC — u paru s validnim imenom provjerava da neispravna riječ samostalno mijenja ishod validacije imena.
    [TestMethod]
    public async Task UnosPodataka_NeispravnoIme_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.ImePrezime = "amar Hadžić";

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey(nameof(model.ImePrezime)));
    }

    // White-box: Condition Coverage i MC/DC — jedna riječ čini uslov broja riječi netačnim, dok je uslov ispravnosti riječi tačan.
    [TestMethod]
    public async Task UnosPodataka_ImeOdJedneRijeci_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.ImePrezime = "Amar";

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey(nameof(model.ImePrezime)));
    }

    // White-box: Condition Coverage — prazno ime pokriva ranu granu string.IsNullOrWhiteSpace.
    [TestMethod]
    public async Task UnosPodataka_PraznoIme_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.ImePrezime = "   ";

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey(nameof(model.ImePrezime)));
    }

    // White-box: Condition Coverage i MC/DC — datum mlađi od 3 mjeseca čini prvi poređeni uslov datuma netačnim.
    [TestMethod]
    public async Task UnosPodataka_DatumMladjiOdTriMjeseca_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.DatumRodjenja = DateTime.Today.AddMonths(-2);

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey(nameof(model.DatumRodjenja)));
    }

    // White-box: Condition Coverage i MC/DC — datum stariji od 7 godina čini drugi poređeni uslov datuma netačnim.
    [TestMethod]
    public async Task UnosPodataka_DatumStarijiOdSedamGodina_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.DatumRodjenja = DateTime.Today.AddYears(-7).AddDays(-1);

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey(nameof(model.DatumRodjenja)));
    }

    // White-box: Branch/Decision i Condition Coverage — datum tačno 3 mjeseca starosti zadovoljava donju granicu inkluzivno.
    [TestMethod]
    public async Task UnosPodataka_DatumTacnoTriMjeseca_SpremaPodatke()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.DatumRodjenja = DateTime.Today.AddMonths(-3);

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual(DateTime.Today.AddMonths(-3), (await _baza.Djeca.SingleAsync()).DatumRodjenja);
    }

    // White-box: Branch/Decision i Condition Coverage — datum tačno 7 godina starosti zadovoljava gornju granicu inkluzivno.
    [TestMethod]
    public async Task UnosPodataka_DatumTacnoSedamGodina_SpremaPodatke()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.DatumRodjenja = DateTime.Today.AddYears(-7);

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual(DateTime.Today.AddYears(-7), (await _baza.Djeca.SingleAsync()).DatumRodjenja);
    }

    // White-box: Branch/Decision i Condition Coverage — alergija od 101 znaka ne prolazi granicu od 100.
    [TestMethod]
    public async Task UnosPodataka_PredugackaAlergija_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.Alergije = new List<string> { new('a', 101) };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey("Alergije"));
    }

    // White-box: Branch/Decision i Condition Coverage — bolest od 101 znaka ne prolazi granicu od 100.
    [TestMethod]
    public async Task UnosPodataka_PredugackaBolest_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.Bolesti = new List<string> { new('b', 101) };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey("Bolesti"));
    }

    // White-box: Branch/Decision i Condition Coverage — stavka od tačno 100 znakova zadovoljava uslov dužine i prolazi kroz upisnu granu.
    [TestMethod]
    public async Task UnosPodataka_AlergijaTacnoStoZnakova_SpremaPodatke()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.Alergije = new List<string> { new('a', 100) };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual(100, (await _baza.AlergijeDjece.SingleAsync()).Naziv.Length);
    }

    // White-box: Branch/Decision i Condition Coverage — nazivi alergija koji se razlikuju samo razmacima/veličinom slova su duplikati.
    [TestMethod]
    public async Task UnosPodataka_DuplikatAlergije_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.Alergije = new List<string> { "Mlijeko", " mlijeko " };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey("Alergije"));
    }

    // White-box: Branch/Decision i Condition Coverage — dvije bolesti jednake nakon normalizacije aktiviraju granu duplikata bolesti.
    [TestMethod]
    public async Task UnosPodataka_DuplikatBolesti_VracaViewSaGreskom()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        var model = NapraviModel(dijete.Id);
        model.Bolesti = new List<string> { "Astma", "ASTMA" };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.IsTrue(_kontroler.ModelState.ContainsKey("Bolesti"));
    }

    // White-box: Loop Testing — lista alergija ima 0 iteracija; uklanja se ranija alergija, a bolesti se i dalje čuvaju.
    [TestMethod]
    public async Task UnosPodataka_PraznaListaAlergija_UklanjaPostojecuAlergiju()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        await DodajZdravstvenePodatke(dijete);
        var model = NapraviModel(dijete.Id);
        model.Alergije = new List<string>();
        model.Bolesti = new List<string>();

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual(0, await _baza.AlergijeDjece.CountAsync());
        Assert.AreEqual(0, await _baza.BolestiDjece.CountAsync());
    }

    // White-box: Branch/Decision i Condition Coverage — null liste preskaču dodavanje stavki, ali prethodni zapisi se uklanjaju.
    [TestMethod]
    public async Task UnosPodataka_NullListeAlergijaIBolesti_UklanjaPostojeceZapise()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        await DodajZdravstvenePodatke(dijete);
        var model = NapraviModel(dijete.Id);
        model.Alergije = null!;
        model.Bolesti = null!;

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual(0, await _baza.AlergijeDjece.CountAsync());
        Assert.AreEqual(0, await _baza.BolestiDjece.CountAsync());
    }

    // White-box: Branch/Decision i Data-flow — null napomena bira praznu zamjensku vrijednost, a null liste preskaču dodavanje stavki.
    [TestMethod]
    public async Task UnosPodataka_NullNapomenaIListe_SpremaPrazneVrijednosti()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        await DodajZdravstvenePodatke(dijete);
        var model = NapraviModel(dijete.Id);
        model.Alergije = null!;
        model.Bolesti = null!;
        model.DodatnaNapomena = null;

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        var spremljeno = await _baza.Djeca
            .Include(d => d.Alergije).Include(d => d.Bolesti)
            .SingleAsync(d => d.Id == dijete.Id);
        Assert.AreEqual(string.Empty, spremljeno.DodatnaNapomena);
        Assert.AreEqual(0, spremljeno.Alergije.Count);
        Assert.AreEqual(0, spremljeno.Bolesti.Count);
    }

    // White-box: Loop Testing, Condition Coverage i ostvariva Path Coverage — više stavki i prazna stavka pokrivaju višestruke iteracije i preskakanje praznog unosa.
    [TestMethod]
    public async Task UnosPodataka_ViseAlergijaIBolesti_ZamjenjujeStareZapise()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        await DodajZdravstvenePodatke(dijete);
        var model = NapraviModel(dijete.Id);
        model.Alergije = new List<string> { "Mlijeko", "  ", "Jaja" };
        model.Bolesti = new List<string> { "Astma", "Dijabetes" };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        var alergije = await _baza.AlergijeDjece.Select(a => a.Naziv).OrderBy(n => n).ToListAsync();
        var bolesti = await _baza.BolestiDjece.Select(b => b.Naziv).OrderBy(n => n).ToListAsync();
        CollectionAssert.AreEqual(new List<string> { "Jaja", "Mlijeko" }, alergije);
        CollectionAssert.AreEqual(new List<string> { "Astma", "Dijabetes" }, bolesti);
    }

    // White-box: Statement/Line i Data-flow — nevalidna alergija vraća se prije izmjene djeteta i brisanja/zamjene postojećih zapisa.
    [TestMethod]
    public async Task UnosPodataka_NevalidniPodaci_NeMijenjajuPostojeceZapise()
    {
        PrijaviKorisnika(1);
        var dijete = await DodajDijete();
        await DodajZdravstvenePodatke(dijete);
        var originalniDatum = dijete.DatumRodjenja;
        var model = NapraviModel(dijete.Id);
        model.ImePrezime = "Novo Ime";
        model.DatumRodjenja = DateTime.Today.AddMonths(-1);
        model.Alergije = new List<string> { new('x', 101) };

        var rezultat = await _kontroler.UnosPodataka(model);

        Assert.IsInstanceOfType<ViewResult>(rezultat);
        var spremljeno = await _baza.Djeca
            .Include(d => d.Alergije).Include(d => d.Bolesti)
            .SingleAsync(d => d.Id == dijete.Id);
        Assert.AreEqual("Amar Hadžić", spremljeno.ImePrezime);
        Assert.AreEqual(originalniDatum, spremljeno.DatumRodjenja);
        Assert.AreEqual("Postojeća napomena", spremljeno.DodatnaNapomena);
        Assert.AreEqual("Stara alergija", spremljeno.Alergije.Single().Naziv);
        Assert.AreEqual("Stara bolest", spremljeno.Bolesti.Single().Naziv);
    }
}
