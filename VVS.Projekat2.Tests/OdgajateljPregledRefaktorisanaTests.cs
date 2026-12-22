using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using EVrtic.Controllers;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace VVS.Projekat2.Tests
{
    [TestClass]
    public class OdgajateljPregledRefaktorisanaTests
    {
        private static readonly DateTime Ponedjeljak = new DateTime(2026, 11, 16);

        // Zajednicka priprema testova; originalna metoda nije izmijenjena.
        private static ApplicationDbContext KreirajContext()
        {
            var opcije = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ApplicationDbContext(opcije);
        }

        private static SazetakAktivnostiController KreirajKontroler(
            ApplicationDbContext context, Korisnik? korisnik)
        {
            var userManager = new Mock<UserManager<Korisnik>>(
                Mock.Of<IUserStore<Korisnik>>(),
                null!, null!, null!, null!,
                null!, null!, null!, null!);

            userManager
                .Setup(u => u.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
                .ReturnsAsync(korisnik);

            return new SazetakAktivnostiController(context, userManager.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }

        private static Odgajatelj DodajOdgajatelja(ApplicationDbContext context, int id = 1)
        {
            var korisnik = new Odgajatelj
            {
                Id = id,
                ImePrezime = $"Odgajatelj {id}",
                UserName = $"odgajatelj{id}"
            };
            context.Odgajatelji.Add(korisnik);
            return korisnik;
        }

        private static void DodajGrupu(ApplicationDbContext context, int id, int odgajateljId)
        {
            context.Grupe.Add(new Grupa
            {
                Id = id,
                ImeGrupe = $"Grupa {id}",
                OdgajateljId = odgajateljId
            });
        }

        private static void DodajDijete(ApplicationDbContext context, int id,
            int? grupaId = 1, bool aktivno = true)
        {
            context.Djeca.Add(new Dijete
            {
                Id = id,
                ImePrezime = $"Dijete {id:D2}",
                IdentifikacioniKod = $"TEST{id:D3}",
                DatumRodjenja = new DateTime(2022, 1, 1),
                GrupaId = grupaId,
                Aktivno = aktivno
            });
        }

        private static void DodajIzvjestaj(ApplicationDbContext context, int dijeteId,
            DateTime datum, int spavanje, bool imaDorucak = true, bool imaRucak = true,
            StatusObroka statusDorucka = StatusObroka.POTPUNO_POJEDENO,
            StatusObroka statusRucka = StatusObroka.DJELIMICNO_POJEDENO,
            string napomena = "")
        {
            context.DnevniIzvjestaji.Add(new DnevniIzvjestaj
            {
                DijeteId = dijeteId,
                Datum = datum,
                Dorucak = imaDorucak ? "Dorucak" : "",
                Rucak = imaRucak ? "Rucak" : "",
                StatusDorucka = statusDorucka,
                StatusRucka = statusRucka,
                SpavanjeMinuta = spavanje,
                NapomenaAktivnosti = napomena
            });
        }

        private static void DodajEvidenciju(ApplicationDbContext context, int dijeteId,
            DateTime datum, TipDogadjaja tip = TipDogadjaja.DOLAZAK,
            StatusEvidencije status = StatusEvidencije.EVIDENTIRANO)
        {
            context.EvidencijeDolaskaOdlaska.Add(new EvidencijaDolaskaOdlaska
            {
                DijeteId = dijeteId,
                VrijemeDogadjaja = datum,
                TipDogadjaja = tip,
                StatusEvidencije = status,
                UneseniKodDjeteta = $"TEST{dijeteId:D3}"
            });
        }

        private static OdgajateljSazetakPregledViewModel DohvatiModel(IActionResult rezultat)
        {
            Assert.IsInstanceOfType(rezultat, typeof(ViewResult));
            var view = (ViewResult)rezultat;
            Assert.IsInstanceOfType(view.Model, typeof(OdgajateljSazetakPregledViewModel));
            return (OdgajateljSazetakPregledViewModel)view.Model!;
        }

        // SC01 / P01 - Statement, Branch, Path Coverage.
        // Neprijavljen korisnik: 1-2-3-38.
        [TestMethod]
        public async Task OdgajateljPregled_KorisnikNijePrijavljen()
        {
            using var context = KreirajContext();
            var controller = KreirajKontroler(context, null);

            var rezultat = await controller.OdgajateljPregledRefaktorisana();

            Assert.IsInstanceOfType(rezultat, typeof(RedirectToPageResult));
            var redirect = (RedirectToPageResult)rezultat;
            Assert.AreEqual("/Account/Login", redirect.PageName);
        }

        // SC02 / P02 - Statement, Branch, Path Coverage.
        // Mjesec i grupa, bez generisanja: 1-2-4-5-6-7-8-9-11-12-14-15-17-18-19-38.
        [TestMethod]
        public async Task OdgajateljPregled_MjesecBezGenerisanja()
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana(
                "Mjesec", new DateTime(2026, 11, 17, 12, 0, 0), 1, false);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual("Mjesec", vm.Period);
            Assert.AreEqual(new DateTime(2026, 11, 1), vm.DatumPocetka);
            Assert.AreEqual(new DateTime(2026, 11, 30), vm.DatumKraja);
            Assert.AreEqual<int?>(1, vm.OdabranaGrupaId);
            Assert.IsFalse(vm.PrikaziSazetak);
            Assert.AreEqual(0, vm.SazeciDjece.Count);
        }

        // SC03 / P03 - Statement, Branch, Path, Loop Coverage.
        // Prazna lista: raniji return, tijelo foreach nije dostignuto.
        // 1-2-4-5-7-8-10-11-13-14-16-17-18-20-21-22-38.
        [TestMethod]
        public async Task OdgajateljPregled_GenerisanjeBezDjece()
        {
            using var context = KreirajContext();
            var korisnik = new Odgajatelj { Id = 1, ImePrezime = "Test odgajatelj" };
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", null, null, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual("Sedmica", vm.Period);
            Assert.IsTrue(vm.PrikaziSazetak);
            Assert.AreEqual(DayOfWeek.Monday, vm.DatumPocetka.DayOfWeek);
            Assert.AreEqual(vm.DatumPocetka.AddDays(4), vm.DatumKraja);
            Assert.AreEqual(0, vm.SazeciDjece.Count);
        }

        // SC04 / P04 - Statement, Branch, Path, Loop i Data Flow Coverage.
        // Dva izvjestaja, dva dolaska, jedan odlazak; jedna iteracija glavne petlje.
        // 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-27-29-30-32-33-34-36-24-37-38.
        [TestMethod]
        public async Task OdgajateljPregled_IspravanProracunSazetka()
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            DodajDijete(context, 1);
            DodajIzvjestaj(context, 1, Ponedjeljak, 120,
                statusDorucka: StatusObroka.POTPUNO_POJEDENO,
                statusRucka: StatusObroka.DJELIMICNO_POJEDENO,
                napomena: "Uspjesna aktivnost");
            DodajIzvjestaj(context, 1, Ponedjeljak.AddDays(1), 60,
                statusDorucka: StatusObroka.NIJE_POJEDENO,
                statusRucka: StatusObroka.POTPUNO_POJEDENO);
            DodajEvidenciju(context, 1, Ponedjeljak.AddHours(8));
            DodajEvidenciju(context, 1, Ponedjeljak.AddHours(15), TipDogadjaja.ODLAZAK);
            DodajEvidenciju(context, 1, Ponedjeljak.AddDays(1).AddHours(8));
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, 1, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(1, vm.SazeciDjece.Count);
            var s = vm.SazeciDjece.Single();
            Assert.AreEqual(2, s.BrojDolazaka);
            Assert.AreEqual(1, s.BrojOdlazaka);
            Assert.AreEqual(2, s.BrojDorucaka);
            Assert.AreEqual(2, s.BrojRucaka);
            Assert.AreEqual(4, s.BrojObroka);
            Assert.AreEqual<double?>(2.0, s.ProsjekDorucka);
            Assert.AreEqual<double?>(2.5, s.ProsjekRucka);
            Assert.AreEqual(180, s.UkupnoSpavanjeMinuta);
            Assert.AreEqual(90, s.ProsjecnoSpavanjeMinuta);
            Assert.AreEqual(1, s.NapomenePoDatumima.Count);
        }

        // SC05 / P05 - Statement, Branch, Path, Data Flow Coverage.
        // Bez obroka i dolazaka; null prosjeci i zastita dijeljenja nulom.
        // 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-28-29-31-32-33-35-36-24-37-38.
        [TestMethod]
        public async Task OdgajateljPregled_BezObrokaIDolazaka()
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            DodajDijete(context, 1);
            DodajIzvjestaj(context, 1, Ponedjeljak, 60, false, false);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, 1, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(1, vm.SazeciDjece.Count);
            var s = vm.SazeciDjece.Single();
            Assert.AreEqual(0, s.BrojDolazaka);
            Assert.AreEqual(0, s.BrojOdlazaka);
            Assert.AreEqual(0, s.BrojDorucaka);
            Assert.AreEqual(0, s.BrojRucaka);
            Assert.AreEqual(0, s.BrojObroka);
            Assert.IsNull(s.ProsjekDorucka);
            Assert.IsNull(s.ProsjekRucka);
            Assert.AreEqual(60, s.UkupnoSpavanjeMinuta);
            Assert.AreEqual(0, s.ProsjecnoSpavanjeMinuta);
            Assert.AreEqual(
                "Nema dovoljno podataka za ocjenu spavanja jer nema evidentiranih dolazaka.",
                s.OcjenaSpavanja);
            Assert.AreEqual(0, s.NapomenePoDatumima.Count);
        }

        // CC01 - Condition Coverage i MC/DC scenariji predikata A.
        // Cetiri djeteta: vlastito aktivno, neaktivno, bez grupe, tudja grupa.
        // Uslov Contains nije definisan kod null GrupaId; koristi se kratki spoj.
        [TestMethod]
        public async Task OdgajateljPregled_FiltriranjeDjece()
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajOdgajatelja(context, 2);
            DodajGrupu(context, 1, 1);
            DodajGrupu(context, 2, 2);
            DodajDijete(context, 1, 1, true);
            DodajDijete(context, 2, 1, false);
            DodajDijete(context, 3, null, true);
            DodajDijete(context, 4, 2, true);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, null, false);

            var vm = DohvatiModel(rezultat);
            CollectionAssert.AreEqual(new[] { 1 }, vm.Djeca.Select(d => d.Id).ToArray());
        }

        // Podaci A: sve ostvarive kombinacije aktivnosti i kategorije grupe.
        // Kategorija 0 = null, 1 = vlastita, 2 = tudja grupa.
        public static IEnumerable<object[]> PodaciPredikatA()
        {
            foreach (bool aktivno in new[] { false, true })
                foreach (int grupa in new[] { 0, 1, 2 })
                    yield return new object[] { aktivno, grupa, aktivno && grupa == 1 };
        }

        // CC-A / MCC-A / MC-DC-A - Condition i Multiple Condition Coverage.
        // Svaka od sest ostvarivih kombinacija A; MC/DC parovi za aktivnost
        // (false/true, grupa 1) i pripadnost (true, grupa 2/1).
        // Za A3 (null) A4 nije definisan: ogranicenje unique-cause MC/DC.
        [TestMethod]
        [DynamicData(nameof(PodaciPredikatA), DynamicDataSourceType.Method)]
        public async Task PredikatA_KombinacijeDjece(bool aktivno, int grupa, bool ukljuceno)
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajOdgajatelja(context, 2);
            DodajGrupu(context, 1, 1);
            DodajGrupu(context, 2, 2);
            DodajDijete(context, 1, grupa == 0 ? (int?)null : grupa, aktivno);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, null, false);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(ukljuceno, vm.Djeca.Any(d => d.Id == 1));
            Assert.AreEqual(ukljuceno ? 1 : 0, vm.Djeca.Count());
        }

        // Datumske kategorije: prije, donja granica, unutar, gornja granica, poslije.
        // Odabrana sedmica: 16-20.11.2026; svi datumi su radni dani.
        // Kombinacija datum < pocetak i datum > kraj nije ostvariva.
        public static IEnumerable<object[]> PodaciPredikatB()
        {
            foreach (bool pripada in new[] { false, true })
                foreach (int pomak in new[] { -3, 0, 2, 4, 7 })
                    yield return new object[] { pripada, pomak,
                        pripada && pomak >= 0 && pomak <= 4 };
        }

        // CC-B / MCC-B / MC-DC-B - Condition i Multiple Condition Coverage.
        // Izvjestaj za vlastito/tudje dijete i pet datumskih kategorija.
        // MC/DC: s istim ostalim uslovima mijenjati pripadnost/donju/gornju granicu.
        // Pripadnost je dodatno filtrirana kasnije po djetetu, pa je moguce maskiranje
        // prvog uslova u izlazu. Test potvrduje konacni rezultat, ne interni SQL tok.
        [TestMethod]
        [DynamicData(nameof(PodaciPredikatB), DynamicDataSourceType.Method)]
        public async Task PredikatB_KombinacijeIzvjestaja(bool pripada, int pomak, bool ukljucen)
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajOdgajatelja(context, 2);
            DodajGrupu(context, 1, 1);
            DodajGrupu(context, 2, 2);
            DodajDijete(context, 1, 1);
            DodajDijete(context, 2, 2);
            DodajIzvjestaj(context, pripada ? 1 : 2, Ponedjeljak.AddDays(pomak), 60,
                napomena: "Izvjestaj");
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, null, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(1, vm.SazeciDjece.Count);
            var s = vm.SazeciDjece.Single();
            Assert.AreEqual(1, s.Dijete.Id);
            Assert.AreEqual(ukljucen ? 1 : 0, s.BrojDorucaka);
            Assert.AreEqual(ukljucen ? 1 : 0, s.BrojRucaka);
            Assert.AreEqual(ukljucen ? 2 : 0, s.BrojObroka);
            Assert.AreEqual(ukljucen ? 60 : 0, s.UkupnoSpavanjeMinuta);
            Assert.AreEqual(ukljucen ? 1 : 0, s.NapomenePoDatumima.Count);
        }

        // Sve ostvarive kombinacije C: pripadnost * status * datumska kategorija.
        public static IEnumerable<object[]> PodaciPredikatC()
        {
            foreach (bool pripada in new[] { false, true })
                foreach (bool evidentirano in new[] { false, true })
                    foreach (int pomak in new[] { -3, 0, 2, 4, 7 })
                        yield return new object[] { pripada, evidentirano, pomak,
                            pripada && evidentirano && pomak >= 0 && pomak <= 4 };
        }

        // CC-C / MCC-C / MC-DC-C - Condition i Multiple Condition Coverage.
        // Dolazak/odlazak vlastitog ili tudjeg djeteta, evidentiran/odbijen, datum.
        // MC/DC parovi oko svih true: mijenja se jedan uslov po parovima.
        // Kao kod B, kasniji filter po djetetu moze maskirati pripadnost u izlazu.
        [TestMethod]
        [DynamicData(nameof(PodaciPredikatC), DynamicDataSourceType.Method)]
        public async Task PredikatC_KombinacijeEvidencija(
            bool pripada, bool evidentirano, int pomak, bool ukljucena)
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajOdgajatelja(context, 2);
            DodajGrupu(context, 1, 1);
            DodajGrupu(context, 2, 2);
            DodajDijete(context, 1, 1);
            DodajDijete(context, 2, 2);
            int dijeteId = pripada ? 1 : 2;
            var status = evidentirano ? StatusEvidencije.EVIDENTIRANO : StatusEvidencije.ODBIJENO;
            DodajEvidenciju(context, dijeteId, Ponedjeljak.AddDays(pomak).AddHours(8),
                TipDogadjaja.DOLAZAK, status);
            DodajEvidenciju(context, dijeteId, Ponedjeljak.AddDays(pomak).AddHours(15),
                TipDogadjaja.ODLAZAK, status);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, null, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(1, vm.SazeciDjece.Count);
            var s = vm.SazeciDjece.Single();
            Assert.AreEqual(1, s.Dijete.Id);
            Assert.AreEqual(ukljucena ? 1 : 0, s.BrojDolazaka);
            Assert.AreEqual(ukljucena ? 1 : 0, s.BrojOdlazaka);
        }

        // Svih 8 kombinacija tri odluke unutar tijela foreach.
        // D0R1A1 je P09; D1R0A1 je P10. D1R1A1 i D0R0A0 ponavljaju
        // strukturne ishode SC04 i SC05, ali su dio sistematicnog skupa kombinacija.
        // P06: grupaId=null; P07: mjesec; P08: pocetak=null.
        public static IEnumerable<object[]> PodaciPutanje()
        {
            foreach (bool dorucak in new[] { false, true })
                foreach (bool rucak in new[] { false, true })
                    foreach (bool dolazak in new[] { false, true })
                        yield return new object[] {
                            $"D{(dorucak ? 1 : 0)}R{(rucak ? 1 : 0)}A{(dolazak ? 1 : 0)}",
                            "Sedmica", true, true, dorucak, rucak, dolazak };
            yield return new object[] { "P06", "Sedmica", false, true, true, true, true };
            yield return new object[] { "P07", "Mjesec", true, true, true, true, true };
            yield return new object[] { "P08", "Sedmica", true, false, true, true, true };
        }

        // PATH - Path, Branch i Data Flow Coverage.
        // Jedna iteracija: sve kombinacije prisustva dorucka, rucka i dolaska.
        // Dodatno nezavisne promjene izbora grupe, perioda i pocetnog datuma.
        [TestMethod]
        [DynamicData(nameof(PodaciPutanje), DynamicDataSourceType.Method)]
        public async Task Putanje_KombinacijeOdluka(
            string slucaj, string period, bool odabranaGrupa, bool zadanPocetak,
            bool dorucak, bool rucak, bool dolazak)
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            DodajDijete(context, 1);

            DateTime danas = DateTime.Today;
            DateTime datum = zadanPocetak
                ? Ponedjeljak
                : danas.AddDays(-(((int)danas.DayOfWeek + 6) % 7));

            DodajIzvjestaj(context, 1, datum, 60, dorucak, rucak);
            if (dolazak)
                DodajEvidenciju(context, 1, datum.AddHours(8));
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana(period,
                zadanPocetak ? datum : (DateTime?)null,
                odabranaGrupa ? 1 : (int?)null, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(period, vm.Period, slucaj);
            Assert.AreEqual<int?>(odabranaGrupa ? 1 : (int?)null, vm.OdabranaGrupaId);
            Assert.AreEqual(1, vm.SazeciDjece.Count, slucaj);
            var s = vm.SazeciDjece.Single();
            Assert.AreEqual(dorucak ? 1 : 0, s.BrojDorucaka, slucaj);
            Assert.AreEqual(rucak ? 1 : 0, s.BrojRucaka, slucaj);
            Assert.AreEqual<double?>(dorucak ? 3.0 : (double?)null, s.ProsjekDorucka);
            Assert.AreEqual<double?>(rucak ? 2.0 : (double?)null, s.ProsjekRucka);
            Assert.AreEqual(dolazak ? 1 : 0, s.BrojDolazaka, slucaj);
            Assert.AreEqual(60, s.UkupnoSpavanjeMinuta, slucaj);
            Assert.AreEqual(dolazak ? 60 : 0, s.ProsjecnoSpavanjeMinuta, slucaj);
        }

        // LOOP / P11 - Loop Coverage, Path Coverage, Data Flow Coverage.
        // Dvije iteracije (P11) i vise iteracija (5).
        // Nula: SC03 (raniji return); jedna: SC04/SC05.
        // Nema definisane maksimalne granice N u metodi, zato N-1/N/N+1 nije definisano.
        [TestMethod]
        [DataRow(2)]
        [DataRow(5)]
        public async Task Petlja_ObradaViseDjece(int brojDjece)
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            for (int i = 1; i <= brojDjece; i++)
            {
                DodajDijete(context, i);
                DodajIzvjestaj(context, i, Ponedjeljak, 30 * i);
                DodajEvidenciju(context, i, Ponedjeljak.AddHours(8));
            }
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, 1, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(brojDjece, vm.SazeciDjece.Count);
            CollectionAssert.AreEqual(Enumerable.Range(1, brojDjece).ToArray(),
                vm.SazeciDjece.Select(s => s.Dijete.Id).ToArray());
            foreach (var s in vm.SazeciDjece)
            {
                Assert.AreEqual(2, s.BrojObroka);
                Assert.AreEqual(1, s.BrojDolazaka);
                Assert.AreEqual(30 * s.Dijete.Id, s.UkupnoSpavanjeMinuta);
                Assert.AreEqual(30 * s.Dijete.Id, s.ProsjecnoSpavanjeMinuta);
            }
        }

        // DF01 - Data Flow Coverage i Condition Coverage pomocne provjere radnog dana.
        // U mjesecnom periodu petak je ukljucen, subota i nedjelja iskljucene
        // iz dnevnih izvjestaja i evidencija. Mjesecni period ukljucuje sve tri datumski.
        [TestMethod]
        public async Task DataFlow_VikendNeUlaziUSazetak()
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            DodajDijete(context, 1);
            for (int i = 4; i <= 6; i++)
            {
                DodajIzvjestaj(context, 1, Ponedjeljak.AddDays(i), i == 4 ? 60 : 200,
                    napomena: i == 4 ? "Petak" : "Vikend");
                DodajEvidenciju(context, 1, Ponedjeljak.AddDays(i).AddHours(8));
            }
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Mjesec", Ponedjeljak, 1, true);

            var vm = DohvatiModel(rezultat);
            var s = vm.SazeciDjece.Single();
            Assert.AreEqual(1, s.BrojDolazaka);
            Assert.AreEqual(2, s.BrojObroka);
            Assert.AreEqual(60, s.UkupnoSpavanjeMinuta);
            Assert.AreEqual(60, s.ProsjecnoSpavanjeMinuta);
            Assert.AreEqual("Petak", s.NapomenePoDatumima.Single().Tekst);
        }

        // DF02 - Data Flow Coverage i Loop Coverage.
        // Definicije i upotrebe: ID djeteta, izvjestaji, ocjene, broj dolazaka,
        // ukupno i prosjecno spavanje, napomene po datumu. Podaci dva djeteta
        // moraju ostati odvojeni; provjera cjelobrojnog dijeljenja 181/2 = 90.
        [TestMethod]
        public async Task DataFlow_OdvojeniPodaciDjeceICjelobrojnoDijeljenje()
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            DodajGrupu(context, 1, 1);
            DodajDijete(context, 1);
            DodajDijete(context, 2);
            // Obrnut redoslijed unosa, metoda treba sortirati izvjestaje po datumu.
            DodajIzvjestaj(context, 1, Ponedjeljak.AddDays(1), 61,
                statusDorucka: StatusObroka.NIJE_POJEDENO, napomena: "Druga");
            DodajIzvjestaj(context, 1, Ponedjeljak, 120, napomena: "Prva");
            DodajIzvjestaj(context, 2, Ponedjeljak, 25, false, true,
                statusRucka: StatusObroka.POTPUNO_POJEDENO, napomena: "Drugo dijete");
            DodajEvidenciju(context, 1, Ponedjeljak.AddHours(8));
            DodajEvidenciju(context, 1, Ponedjeljak.AddDays(1).AddHours(8));
            DodajEvidenciju(context, 1, Ponedjeljak.AddHours(15), TipDogadjaja.ODLAZAK);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana("Sedmica", Ponedjeljak, 1, true);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(2, vm.SazeciDjece.Count);
            var prvi = vm.SazeciDjece.Single(s => s.Dijete.Id == 1);
            var drugi = vm.SazeciDjece.Single(s => s.Dijete.Id == 2);
            Assert.AreEqual(2, prvi.BrojDolazaka);
            Assert.AreEqual(1, prvi.BrojOdlazaka);
            Assert.AreEqual<double?>(2.0, prvi.ProsjekDorucka);
            Assert.AreEqual(181, prvi.UkupnoSpavanjeMinuta);
            Assert.AreEqual(90, prvi.ProsjecnoSpavanjeMinuta);
            CollectionAssert.AreEqual(new[] { "Prva", "Druga" },
                prvi.NapomenePoDatumima.Select(n => n.Tekst).ToArray());
            Assert.AreEqual(0, drugi.BrojDolazaka);
            Assert.AreEqual(0, drugi.BrojDorucaka);
            Assert.AreEqual(1, drugi.BrojRucaka);
            Assert.IsNull(drugi.ProsjekDorucka);
            Assert.AreEqual<double?>(3.0, drugi.ProsjekRucka);
            Assert.AreEqual(25, drugi.UkupnoSpavanjeMinuta);
            Assert.AreEqual(0, drugi.ProsjecnoSpavanjeMinuta);
            Assert.AreEqual("Drugo dijete", drugi.NapomenePoDatumima.Single().Tekst);
        }

        // DF03 - Data Flow Coverage i Branch Coverage.
        // Normalizacija perioda: mjesec nezavisno od velicine slova,
        // druge vrijednosti prelaze na sedmicu; vrijeme pocetnog datuma se uklanja.
        [TestMethod]
        [DataRow("mJeSeC", "Mjesec", 1, 30)]
        [DataRow("Nepoznat", "Sedmica", 16, 20)]
        public async Task DataFlow_NormalizacijaPerioda(string ulaz, string ocekivaniPeriod,
            int prviDan, int zadnjiDan)
        {
            using var context = KreirajContext();
            var korisnik = DodajOdgajatelja(context);
            await context.SaveChangesAsync();
            var controller = KreirajKontroler(context, korisnik);

            var rezultat = await controller.OdgajateljPregledRefaktorisana(ulaz,
                Ponedjeljak.AddDays(1).AddHours(13), null, false);

            var vm = DohvatiModel(rezultat);
            Assert.AreEqual(ocekivaniPeriod, vm.Period);
            Assert.AreEqual(new DateTime(2026, 11, prviDan), vm.DatumPocetka);
            Assert.AreEqual(new DateTime(2026, 11, zadnjiDan), vm.DatumKraja);
            Assert.AreEqual(0, vm.SazeciDjece.Count);
        }
    }
}
