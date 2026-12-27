using System.Security.Claims;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace eVrticSistem.Benchmarks;

[MemoryDiagnoser]
[InProcess]
public class UnosPodatakaBenchmarks
{
    private const int RoditeljId = 1;
    private DbContextOptions<ApplicationDbContext> _opcije = null!;
    private BenchmarkUserManager _userManager = null!;
    private UnosPodatakaViewModel _model = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        var root = new InMemoryDatabaseRoot();
        _opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString(), root)
            .Options;

        Korisnik roditelj;
        using (var context = new ApplicationDbContext(_opcije))
        {
            roditelj = new Korisnik
            {
                Id = RoditeljId,
                UserName = "benchmark-roditelj"
            };
            context.Users.Add(roditelj);

            var dijete = new Dijete
            {
                ImePrezime = "Test Dijete",
                IdentifikacioniKod = "BENCH001",
                DatumRodjenja = DateTime.Today.AddYears(-4),
                DodatnaNapomena = string.Empty,
                RoditeljId = RoditeljId,
                Aktivno = true
            };
            context.Djeca.Add(dijete);
            await context.SaveChangesAsync();

            _model = new UnosPodatakaViewModel
            {
                DijeteId = dijete.Id,
                ImePrezime = "Test Dijete",
                DatumRodjenja = DateTime.Today.AddYears(-4),
                DodatnaNapomena = "Benchmark napomena",
                Alergije = new List<string> { "Mlijeko", "Jaja", "Kikiriki", "Lješnjak" },
                Bolesti = new List<string> { "Astma", "Dijabetes", "Ekcem", "Alergijski rinitis" }
            };
        }

        _userManager = new BenchmarkUserManager(roditelj);

        var rezultat = await Original();
        ProvjeriPreusmjeravanje(rezultat);
        await ProvjeriSacuvanePodatke();

        var tuningRezultat = await Tuning1();
        ProvjeriPreusmjeravanje(tuningRezultat);
        await ProvjeriSacuvanePodatke();

        var tuning2Rezultat = await Tuning2();
        ProvjeriPreusmjeravanje(tuning2Rezultat);
        await ProvjeriSacuvanePodatke();

        var tuning3Rezultat = await Tuning3();
        ProvjeriPreusmjeravanje(tuning3Rezultat);
        await ProvjeriSacuvanePodatke();
    }

    [Benchmark(Baseline = true)]
    public Task<IActionResult> Original()
    {
        return Izvrsi(controller => controller.UnosPodataka(_model));
    }

    [Benchmark]
    public Task<IActionResult> Tuning1()
    {
        return Izvrsi(controller => controller.UnosPodatakaTuning1(_model));
    }

    [Benchmark]
    public Task<IActionResult> Tuning2()
    {
        return Izvrsi(controller => controller.UnosPodatakaTuning2(_model));
    }

    [Benchmark]
    public Task<IActionResult> Tuning3()
    {
        return Izvrsi(controller => controller.UnosPodatakaTuning3(_model));
    }

    private async Task<IActionResult> Izvrsi(
        Func<DijeteController, Task<IActionResult>> poziv)
    {
        using var context = new ApplicationDbContext(_opcije);
        var controller = new DijeteController(context, _userManager)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        return await poziv(controller);
    }

    private static void ProvjeriPreusmjeravanje(IActionResult rezultat)
    {
        if (rezultat is not RedirectToActionResult redirect ||
            redirect.ActionName != "RoditeljHome" ||
            redirect.ControllerName != "Home")
        {
            throw new InvalidOperationException(
                "POST UnosPodataka nije uspješno završio očekivanim preusmjeravanjem.");
        }
    }

    private async Task ProvjeriSacuvanePodatke()
    {
        using var provjera = new ApplicationDbContext(_opcije);
        var sacuvanoDijete = await provjera.Djeca
            .Include(d => d.Alergije)
            .Include(d => d.Bolesti)
            .SingleAsync(d => d.Id == _model.DijeteId);

        if (sacuvanoDijete.ImePrezime != _model.ImePrezime ||
            sacuvanoDijete.DodatnaNapomena != _model.DodatnaNapomena ||
            !sacuvanoDijete.Alergije.Select(a => a.Naziv).OrderBy(n => n)
                .SequenceEqual(_model.Alergije.OrderBy(n => n)) ||
            !sacuvanoDijete.Bolesti.Select(b => b.Naziv).OrderBy(n => n)
                .SequenceEqual(_model.Bolesti.OrderBy(n => n)))
        {
            throw new InvalidOperationException(
                "POST UnosPodataka nije sačuvao očekivane podatke, alergije i bolesti.");
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        if (_opcije != null)
        {
            using var context = new ApplicationDbContext(_opcije);
            context.Database.EnsureDeleted();
        }

        _userManager?.Dispose();
    }

    private sealed class BenchmarkUserManager : UserManager<Korisnik>
    {
        private readonly Task<Korisnik?> _rezultat;

        public BenchmarkUserManager(Korisnik korisnik)
            : base(Mock.Of<IUserStore<Korisnik>>(), null!, null!, null!, null!, null!, null!, null!, null!)
        {
            _rezultat = Task.FromResult<Korisnik?>(korisnik);
        }

        public override Task<Korisnik?> GetUserAsync(ClaimsPrincipal principal)
        {
            return _rezultat;
        }
    }
}
