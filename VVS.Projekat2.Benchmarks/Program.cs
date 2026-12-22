using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace VVS.Projekat2.Benchmarks
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            BenchmarkRunner.Run<OdgajateljPregledBenchmarks>();
        }
    }

    // Vrijeme i memorija: jedan poziv metode po operaciji.
    // BenchmarkDotNet autonomno odredjuje broj ponavljanja u iteracijama.
    [MemoryDiagnoser]
    [SimpleJob(launchCount: 1,
    warmupCount: 3, iterationCount: 10)]
    public class OdgajateljPregledBenchmarks
    {
        private static readonly DateTime Pocetak = new DateTime(2026, 11, 1);
        private const int IzvjestajaPoDjetetu = 20;

        private DbContextOptions<ApplicationDbContext> _opcije = null!;
        private BenchmarkUserManager _userManager = null!;

        [Params(50, 200)]
        public int BrojDjece { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            // Podaci se kreiraju prije mjerenja, jednom za svaki parametar.
            var root = new InMemoryDatabaseRoot();

            _opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString(), root)
                .Options;

            using (var context = new ApplicationDbContext(_opcije))
            {
                var odgajatelj = new Odgajatelj
                {
                    Id = 1,
                    ImePrezime = "Benchmark odgajatelj",
                    UserName = "benchmark"
                };

                context.Odgajatelji.Add(odgajatelj);
                context.Grupe.Add(new Grupa
                {
                    Id = 1,
                    ImeGrupe = "Benchmark grupa",
                    OdgajateljId = 1
                });

                var datumi = Enumerable.Range(0, DateTime.DaysInMonth(Pocetak.Year, Pocetak.Month))
                    .Select(i => Pocetak.AddDays(i))
                    .Where(d => d.DayOfWeek != DayOfWeek.Saturday &&
                                d.DayOfWeek != DayOfWeek.Sunday)
                    .Take(IzvjestajaPoDjetetu)
                    .ToArray();

                for (int i = 1; i <= BrojDjece; i++)
                {
                    context.Djeca.Add(new Dijete
                    {
                        Id = i,
                        ImePrezime = $"Dijete {i:D4}",
                        IdentifikacioniKod = $"BENCH{i:D4}",
                        DatumRodjenja = new DateTime(2022, 1, 1),
                        GrupaId = 1,
                        Aktivno = true
                    });

                    foreach (DateTime datum in datumi)
                    {
                        context.DnevniIzvjestaji.Add(new DnevniIzvjestaj
                        {
                            DijeteId = i,
                            Datum = datum,
                            Dorucak = "Dorucak",
                            StatusDorucka = StatusObroka.POTPUNO_POJEDENO,
                            Rucak = "Rucak",
                            StatusRucka = StatusObroka.DJELIMICNO_POJEDENO,
                            SpavanjeMinuta = 60 + i % 30,
                            NapomenaAktivnosti = "Benchmark napomena"
                        });

                        context.EvidencijeDolaskaOdlaska.AddRange(
                            new EvidencijaDolaskaOdlaska
                            {
                                DijeteId = i,
                                VrijemeDogadjaja = datum.AddHours(8),
                                TipDogadjaja = TipDogadjaja.DOLAZAK,
                                StatusEvidencije = StatusEvidencije.EVIDENTIRANO,
                                UneseniKodDjeteta = $"BENCH{i:D4}"
                            },
                            new EvidencijaDolaskaOdlaska
                            {
                                DijeteId = i,
                                VrijemeDogadjaja = datum.AddHours(15),
                                TipDogadjaja = TipDogadjaja.ODLAZAK,
                                StatusEvidencije = StatusEvidencije.EVIDENTIRANO,
                                UneseniKodDjeteta = $"BENCH{i:D4}"
                            });
                    }
                }

                context.SaveChanges();
                _userManager = new BenchmarkUserManager(odgajatelj);
            }

            // Provjera da se zaista izvrsava cijela metoda,
            // a ne samo neki od ranih return iskaza.
            ProvjeriRezultat(Original().GetAwaiter().GetResult());
            ProvjeriRezultat(Verzija1().GetAwaiter().GetResult());
            ProvjeriRezultat(Verzija2().GetAwaiter().GetResult());
            ProvjeriRezultat(Verzija3().GetAwaiter().GetResult());
        }

        private void ProvjeriRezultat(IActionResult rezultat)
        {
            if (rezultat is not ViewResult view ||
                view.Model is not OdgajateljSazetakPregledViewModel vm ||
                vm.SazeciDjece.Count != BrojDjece)
            {
                throw new InvalidOperationException("Benchmark nije generisao ocekivane sazetke.");
            }

            foreach (var s in vm.SazeciDjece)
            {
                if (s.BrojDolazaka != IzvjestajaPoDjetetu ||
                    s.BrojOdlazaka != IzvjestajaPoDjetetu ||
                    s.BrojObroka != 2 * IzvjestajaPoDjetetu ||
                    s.ProsjekDorucka != 3.0 ||
                    s.ProsjekRucka != 2.0 ||
                    s.UkupnoSpavanjeMinuta != IzvjestajaPoDjetetu * (60 + s.Dijete.Id % 30) ||
                    s.ProsjecnoSpavanjeMinuta != 60 + s.Dijete.Id % 30)
                {
                    throw new InvalidOperationException(
                        $"Neocekivani podaci za dijete {s.Dijete.Id}.");
                }
            }
        }

        private async Task<IActionResult> Izvrsi(
            Func<SazetakAktivnostiController, Task<IActionResult>> poziv)
        {
            // Za svaki poziv koristimo nov DbContext, ali istu bazu:
            // svaka verzija ima identicne uslove i nema prethodno pracenih entiteta.
            // Mjerenje ukljucuje zajednicki trosak pripreme i otpustanja konteksta.
            using var context = new ApplicationDbContext(_opcije);

            var controller = new SazetakAktivnostiController(context, _userManager)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            return await poziv(controller);
        }

        // V0: originalna metoda - bez optimizacija.
        [Benchmark(Baseline = true)]
        public Task<IActionResult> Original()
        {
            return Izvrsi(c => c.OdgajateljPregled(
                period: "Mjesec",
                pocetak: Pocetak,
                grupaId: null,
                generisi: true));
        }

        [Benchmark]
        public Task<IActionResult> Verzija1()
        {
            return Izvrsi(c => c.OdgajateljPregled1(
                period: "Mjesec",
                pocetak: Pocetak,
                grupaId: null,
                generisi: true));
        }

        [Benchmark]
        public Task<IActionResult> Verzija2()
        {
            return Izvrsi(c => c.OdgajateljPregled2(
                period: "Mjesec",
                pocetak: Pocetak,
                grupaId: null,
                generisi: true));
        }

        [Benchmark]
        public Task<IActionResult> Verzija3()
        {
            return Izvrsi(c => c.OdgajateljPregled3(
                period: "Mjesec",
                pocetak: Pocetak,
                grupaId: null,
                generisi: true));
        }

        // Kasnije dodajemo jos tri benchmark metode: Verzija1, Verzija2, Verzija3.
        // Sve ce koristiti isti Izvrsi, Pocetak i BrojDjece.

        [GlobalCleanup]
        public void Cleanup()
        {
            using var context = new ApplicationDbContext(_opcije);
            context.Database.EnsureDeleted();
            _userManager.Dispose();
        }

        // Kontrolisana zamjena autentifikacije: ne gomila Moq istoriju poziva
        // tokom velikog broja ponavljanja.
        private sealed class BenchmarkUserManager : UserManager<Korisnik>
        {
            private readonly Task<Korisnik?> _rezultat;

            public BenchmarkUserManager(Korisnik korisnik)
                : base(Mock.Of<IUserStore<Korisnik>>(),
                    null!, null!, null!, null!, null!, null!, null!, null!)
            {
                _rezultat = Task.FromResult<Korisnik?>(korisnik);
            }

            public override Task<Korisnik?> GetUserAsync(ClaimsPrincipal principal)
            {
                return _rezultat;
            }
        }
    }
}
