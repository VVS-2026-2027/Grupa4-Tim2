using System.Security.Claims;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;

BenchmarkRunner.Run<SacuvajAktivnostiBenchmarks>();

[MemoryDiagnoser]
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 10)]
public class SacuvajAktivnostiBenchmarks
{
    private const int DijeteId = 101;
    private static readonly DateTime Dan = new(2026, 11, 18);

    private DbContextOptions<ApplicationDbContext> _opcije = null!;
    private UserManager<Korisnik> _userManager = null!;

    // Broj starijih zapisa u bazi (evidencije i izvjestaji iz prethodnih dana).
    [Params(100, 1000)]
    public int BrojZapisa { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var odgajatelj = new Odgajatelj { Id = 81, ImePrezime = "Benchmark odgajatelj", UserName = "bench" };

        using (var db = new ApplicationDbContext(_opcije))
        {
            db.Odgajatelji.Add(odgajatelj);
            db.Grupe.Add(new Grupa { Id = 7, ImeGrupe = "Grupa", OdgajateljId = 81 });
            db.Djeca.Add(new Dijete
            {
                Id = DijeteId, ImePrezime = "Dijete", IdentifikacioniKod = "00000101",
                DatumRodjenja = new DateTime(2021, 5, 5), GrupaId = 7, Aktivno = true
            });

            db.EvidencijeDolaskaOdlaska.Add(Dolazak(Dan));
            db.DnevniIzvjestaji.Add(new DnevniIzvjestaj { DijeteId = DijeteId, Datum = Dan, DatumKreiranja = Dan });

            for (int i = 1; i <= BrojZapisa; i++)
            {
                db.EvidencijeDolaskaOdlaska.Add(Dolazak(Dan.AddDays(-i)));
                db.DnevniIzvjestaji.Add(new DnevniIzvjestaj
                {
                    DijeteId = DijeteId, Datum = Dan.AddDays(-i), DatumKreiranja = Dan.AddDays(-i)
                });
            }

            db.SaveChanges();
        }

        _userManager = new LazniUserManager(odgajatelj);

        // Provjera da sve verzije prolaze cijeli uspjesni put, a ne rani return.
        foreach (var poziv in new Func<Task<bool>>[] { Original, Verzija1, Verzija2, Verzija3 })
        {
            if (!poziv().GetAwaiter().GetResult())
                throw new InvalidOperationException("Metoda nije sacuvala aktivnosti.");
        }
    }

    private static EvidencijaDolaskaOdlaska Dolazak(DateTime dan) => new()
    {
        DijeteId = DijeteId,
        TipDogadjaja = TipDogadjaja.DOLAZAK,
        VrijemeDogadjaja = dan.AddHours(8),
        UneseniKodDjeteta = "00000101",
        StatusEvidencije = StatusEvidencije.EVIDENTIRANO
    };

    // Svaki poziv koristi nov DbContext nad istom bazom.
    private async Task<bool> Izvrsi(Func<DnevniIzvjestajController, Task<IActionResult>> poziv)
    {
        using var db = new ApplicationDbContext(_opcije);
        var http = new DefaultHttpContext();
        var kontroler = new DnevniIzvjestajController(db, _userManager)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new PrazanTempData())
        };

        await poziv(kontroler);
        return kontroler.TempData.ContainsKey("Uspjeh");
    }

    [Benchmark(Baseline = true)]
    public Task<bool> Original() => Izvrsi(c => c.SacuvajAktivnosti(
        DijeteId, "2026-11-18", "Kasa", "1", "Supa", "1", "12", "00", "13", "30", "Napomena"));

    [Benchmark]
    public Task<bool> Verzija1() => Izvrsi(c => c.SacuvajAktivnosti1(
        DijeteId, "2026-11-18", "Kasa", "1", "Supa", "1", "12", "00", "13", "30", "Napomena"));

    [Benchmark]
    public Task<bool> Verzija2() => Izvrsi(c => c.SacuvajAktivnosti2(
        DijeteId, "2026-11-18", "Kasa", "1", "Supa", "1", "12", "00", "13", "30", "Napomena"));

    [Benchmark]
    public Task<bool> Verzija3() => Izvrsi(c => c.SacuvajAktivnosti3(
        DijeteId, "2026-11-18", "Kasa", "1", "Supa", "1", "12", "00", "13", "30", "Napomena"));

    private sealed class LazniUserManager : UserManager<Korisnik>
    {
        private readonly Task<Korisnik?> _rezultat;

        public LazniUserManager(Korisnik korisnik)
            : base(Mock.Of<IUserStore<Korisnik>>(), null!, null!, null!, null!, null!, null!, null!, null!)
        {
            _rezultat = Task.FromResult<Korisnik?>(korisnik);
        }

        public override Task<Korisnik?> GetUserAsync(ClaimsPrincipal principal) => _rezultat;
    }

    private sealed class PrazanTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
