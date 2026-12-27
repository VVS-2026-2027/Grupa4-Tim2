using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EVrtic.Data;
using EVrtic.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace EVrtic.Controllers
{
    public class DnevniIzvjestajController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Korisnik> _userManager;

        public DnevniIzvjestajController(ApplicationDbContext context, UserManager<Korisnik> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: DnevniIzvjestaj
        [Authorize(Roles = "ADMINISTRATOR")]

        public async Task<IActionResult> Index()
        {
            return Forbid();
            var applicationDbContext = _context.DnevniIzvjestaji.Include(d => d.Dijete);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: DnevniIzvjestaj/Details/5
        [Authorize(Roles = "ADMINISTRATOR")]

        public async Task<IActionResult> Details(int? id)
        {
            return Forbid();
            if (id == null)
            {
                return NotFound();
            }

            var dnevniIzvjestaj = await _context.DnevniIzvjestaji
                .Include(d => d.Dijete)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (dnevniIzvjestaj == null)
            {
                return NotFound();
            }

            return View(dnevniIzvjestaj);
        }

        // GET: DnevniIzvjestaj/Create
        [Authorize(Roles = "ADMINISTRATOR")]

        public IActionResult Create()
        {
            return Forbid();
            ViewData["DijeteId"] = new SelectList(_context.Djeca, "Id", "IdentifikacioniKod");
            return View();
        }

        // POST: DnevniIzvjestaj/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Datum,Dorucak,StatusDorucka,Rucak,StatusRucka,SpavanjeMinuta,VrijemeDolaska,VrijemeOdlaska,NapomenaAktivnosti,DatumKreiranja,DijeteId")] DnevniIzvjestaj dnevniIzvjestaj)
        {
            return Forbid();
            if (ModelState.IsValid)
            {
                _context.Add(dnevniIzvjestaj);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["DijeteId"] = new SelectList(_context.Djeca, "Id", "IdentifikacioniKod", dnevniIzvjestaj.DijeteId);
            return View(dnevniIzvjestaj);
        }

        // GET: DnevniIzvjestaj/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            return Forbid();
            if (id == null)
            {
                return NotFound();
            }

            var dnevniIzvjestaj = await _context.DnevniIzvjestaji.FindAsync(id);
            if (dnevniIzvjestaj == null)
            {
                return NotFound();
            }
            ViewData["DijeteId"] = new SelectList(_context.Djeca, "Id", "IdentifikacioniKod", dnevniIzvjestaj.DijeteId);
            return View(dnevniIzvjestaj);
        }

        // POST: DnevniIzvjestaj/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Datum,Dorucak,StatusDorucka,Rucak,StatusRucka,SpavanjeMinuta,VrijemeDolaska,VrijemeOdlaska,NapomenaAktivnosti,DatumKreiranja,DijeteId")] DnevniIzvjestaj dnevniIzvjestaj)
        {
            return Forbid();
            if (id != dnevniIzvjestaj.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(dnevniIzvjestaj);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DnevniIzvjestajExists(dnevniIzvjestaj.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["DijeteId"] = new SelectList(_context.Djeca, "Id", "IdentifikacioniKod", dnevniIzvjestaj.DijeteId);
            return View(dnevniIzvjestaj);
        }

        // GET: DnevniIzvjestaj/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            return Forbid();
            if (id == null)
            {
                return NotFound();
            }

            var dnevniIzvjestaj = await _context.DnevniIzvjestaji
                .Include(d => d.Dijete)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (dnevniIzvjestaj == null)
            {
                return NotFound();
            }

            return View(dnevniIzvjestaj);
        }

        // POST: DnevniIzvjestaj/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {

            var dnevniIzvjestaj = await _context.DnevniIzvjestaji.FindAsync(id);
            if (dnevniIzvjestaj != null)
            {
                _context.DnevniIzvjestaji.Remove(dnevniIzvjestaj);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ─── ODGAJATELJ: Evidencija aktivnosti djeteta ───────────────────────
        // (scenarij — odgajatelj unosi obroke (Doručak i Ručak), spavanje i napomene;
        //  izvještaj se može više puta ažurirati u toku istog dana)

        [Authorize(Roles = "ODGAJATELJ")]
        public async Task<IActionResult> EvidencijaAktivnosti(int? dijeteId, string? datum)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var odgajatelj = await _context.Odgajatelji
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);

            if (odgajatelj == null) return RedirectToAction("OdgajateljHome", "Home");

            var odabraniDatum = (datum != null && DateTime.TryParse(datum, out var d))
                ? d.Date
                : DateTime.Today;

            var djeca = await _context.Djeca
                .Include(dj => dj.Grupa)
                .Where(dj => dj.Grupa != null
                    && dj.Grupa.OdgajateljId == odgajatelj.Id
                    && dj.Aktivno)
                .OrderBy(dj => dj.ImePrezime)
                .ToListAsync();

            var vm = new EvidencijaAktivnostiViewModel
            {
                Djeca = djeca,
                OdabraniDijeteId = dijeteId,
                Datum = odabraniDatum
            };

            if (dijeteId.HasValue)
            {
                var odabranoDijete = djeca.FirstOrDefault(d => d.Id == dijeteId.Value);

                if (odabranoDijete == null)
                {
                    return Forbid();
                }

                var provjera = await ProvjeriDozvoluUnosaAktivnosti(dijeteId.Value, odabraniDatum);

                vm.MozeUnositiAktivnosti = provjera.Dozvoljeno;
                vm.PorukaZakljucavanja = provjera.Poruka;
                // Da li ovo dijete već ima sačuvan izvještaj za odabrani dan?
                var postojeci = await _context.DnevniIzvjestaji
                    .FirstOrDefaultAsync(i => i.DijeteId == dijeteId.Value
                        && i.Datum.Date == odabraniDatum);

                vm.PostojeciIzvjestaj = postojeci;

                if (postojeci != null)
                {
                    // Prikaži djetetov vlastiti, već sačuvani unos
                    vm.DorucakTekst = postojeci.Dorucak;
                    vm.RucakTekst = postojeci.Rucak;
                    vm.StatusDoruckaVal = (int)postojeci.StatusDorucka;
                    vm.StatusRuckaVal = (int)postojeci.StatusRucka;
                }
                else
                {
                    // Prvi unos za OVO dijete danas → predloži tekst obroka na osnovu
                    // zadnjeg unesenog izvještaja za TAJ dan (jelovnik je isti za svu djecu).
                    // Status se NE predlaže — odgajatelj ga bira za svako dijete posebno.
                    var danasnji = await _context.DnevniIzvjestaji
                        .Where(i => i.Datum.Date == odabraniDatum)
                        .OrderByDescending(i => i.DatumKreiranja)
                        .ToListAsync();

                    vm.DorucakTekst = danasnji
                        .FirstOrDefault(i => !string.IsNullOrWhiteSpace(i.Dorucak))?.Dorucak ?? string.Empty;
                    vm.RucakTekst = danasnji
                        .FirstOrDefault(i => !string.IsNullOrWhiteSpace(i.Rucak))?.Rucak ?? string.Empty;

                    vm.TekstJePrijedlog = !string.IsNullOrWhiteSpace(vm.DorucakTekst)
                        || !string.IsNullOrWhiteSpace(vm.RucakTekst);
                    // statusi ostaju -1 (ništa nije unaprijed odabrano)
                }
            }

            return View(vm);
        }

        // POST: DnevniIzvjestaj/SacuvajAktivnosti
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ODGAJATELJ")]
        public async Task<IActionResult> SacuvajAktivnosti(
            int DijeteId,
            string Datum,
            string? DorucakTekst,
            string? StatusDorucka,
            string? RucakTekst,
            string? StatusRucka,
            string? SpavanjePocetakSati,
            string? SpavanjePocetakMinuta,
            string? SpavanjeKrajSati,
            string? SpavanjeKrajMinuta,
            string? Napomena)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Unauthorized();

            var odgajatelj = await _context.Odgajatelji
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);

            if (odgajatelj == null) return Forbid();

            if (!DateTime.TryParse(Datum, out var odabraniDatum))
                odabraniDatum = DateTime.Today;

            odabraniDatum = odabraniDatum.Date;

            // Provjeri da li dijete pripada grupi ovog odgajatelja
            var dijete = await _context.Djeca
                .Include(dj => dj.Grupa)
                .FirstOrDefaultAsync(dj => dj.Id == DijeteId
                    && dj.Grupa != null
                    && dj.Grupa.OdgajateljId == odgajatelj.Id);

            if (dijete == null) return NotFound();

            var provjera = await ProvjeriDozvoluUnosaAktivnosti(DijeteId, odabraniDatum);

            if (!provjera.Dozvoljeno)
            {
                TempData["Greska"] = provjera.Poruka;

                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            static bool ImaUnosVremena(params string?[] dijeloviVremena)
            {
                foreach (var dio in dijeloviVremena)
                {
                    if (!string.IsNullOrWhiteSpace(dio))
                        return true;
                }
                return false;
            }

            static bool TryParseVrijeme(string? satiText, string? minuteText, out TimeSpan vrijeme)
            {
                vrijeme = TimeSpan.Zero;

                if (!int.TryParse(satiText, out var sati) || !int.TryParse(minuteText, out var minute))
                    return false;

                if (sati < 0 || sati > 23 || minute < 0 || minute > 59)
                    return false;

                vrijeme = new TimeSpan(sati, minute, 0);
                return true;
            }

            IActionResult VratiNaEvidencijuSaGreskom(string poruka)
            {
                TempData["Greska"] = poruka;
                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            var imaPocetakSpavanja = ImaUnosVremena(SpavanjePocetakSati, SpavanjePocetakMinuta);
            var imaKrajSpavanja = ImaUnosVremena(SpavanjeKrajSati, SpavanjeKrajMinuta);
            TimeSpan? pocetakSpavanja = null;
            TimeSpan? krajSpavanja = null;

            if (imaPocetakSpavanja || imaKrajSpavanja)
            {
                if (!imaPocetakSpavanja || !imaKrajSpavanja)
                {
                    return VratiNaEvidencijuSaGreskom("Unesite i početak i kraj spavanja.");
                }

                if (!TryParseVrijeme(SpavanjePocetakSati, SpavanjePocetakMinuta, out var pocetak)
                    || !TryParseVrijeme(SpavanjeKrajSati, SpavanjeKrajMinuta, out var kraj))
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja nije ispravno uneseno.");
                }

                var najranijeSpavanje = new TimeSpan(8, 0, 0);
                var najkasnijeSpavanje = new TimeSpan(16, 0, 0);

                if (pocetak < najranijeSpavanje || pocetak > najkasnijeSpavanje
                    || kraj < najranijeSpavanje || kraj > najkasnijeSpavanje)
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja mora biti između 08:00 i 16:00.");
                }

                if (kraj <= pocetak)
                {
                    return VratiNaEvidencijuSaGreskom("Kraj spavanja mora biti poslije početka spavanja.");
                }

                pocetakSpavanja = pocetak;
                krajSpavanja = kraj;
            }

            // Pronađi ili kreiraj izvještaj za taj dan (upsert)
            var izvjestaj = await _context.DnevniIzvjestaji
                .FirstOrDefaultAsync(i => i.DijeteId == DijeteId
                    && i.Datum.Date == odabraniDatum);

            if (izvjestaj == null)
            {
                izvjestaj = new DnevniIzvjestaj
                {
                    DijeteId = DijeteId,
                    Datum = odabraniDatum,
                    DatumKreiranja = DateTime.Now
                };
                _context.DnevniIzvjestaji.Add(izvjestaj);
            }

            // Parsiraj status obroka (vrijednost iz radio dugmadi je int)
            StatusObroka ParseStatus(string? val) =>
                int.TryParse(val, out int i) && Enum.IsDefined(typeof(StatusObroka), i)
                    ? (StatusObroka)i
                    : StatusObroka.NIJE_POJEDENO;

            // Obroci: tekst (šta se jelo) + status (koliko je dijete pojelo)
            izvjestaj.Dorucak = (DorucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusDorucka = ParseStatus(StatusDorucka);
            izvjestaj.Rucak = (RucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusRucka = ParseStatus(StatusRucka);

            // Vrijeme spavanja je već validirano iznad.
            // Ako se ne unese ništa, spavanje ostaje prazno i minute se postavljaju na 0.
            izvjestaj.VrijemeDolaska = pocetakSpavanja;
            izvjestaj.VrijemeOdlaska = krajSpavanja;
            izvjestaj.SpavanjeMinuta = pocetakSpavanja.HasValue && krajSpavanja.HasValue
                ? (int)(krajSpavanja.Value - pocetakSpavanja.Value).TotalMinutes
                : 0;

            izvjestaj.NapomenaAktivnosti = Napomena ?? string.Empty;

            await _context.SaveChangesAsync();

            TempData["Uspjeh"] = "Aktivnosti su uspješno sačuvane.";
            return RedirectToAction(nameof(EvidencijaAktivnosti), new
            {
                dijeteId = DijeteId,
                datum = odabraniDatum.ToString("yyyy-MM-dd")
            });
        }

        // Code tuning 1: uklonjena alokacija params niza
        [NonAction]
        public async Task<IActionResult> SacuvajAktivnosti1(
            int DijeteId,
            string Datum,
            string? DorucakTekst,
            string? StatusDorucka,
            string? RucakTekst,
            string? StatusRucka,
            string? SpavanjePocetakSati,
            string? SpavanjePocetakMinuta,
            string? SpavanjeKrajSati,
            string? SpavanjeKrajMinuta,
            string? Napomena)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Unauthorized();

            var odgajatelj = await _context.Odgajatelji
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);

            if (odgajatelj == null) return Forbid();

            if (!DateTime.TryParse(Datum, out var odabraniDatum))
                odabraniDatum = DateTime.Today;

            odabraniDatum = odabraniDatum.Date;

            // Provjeri da li dijete pripada grupi ovog odgajatelja
            var dijete = await _context.Djeca
                .Include(dj => dj.Grupa)
                .FirstOrDefaultAsync(dj => dj.Id == DijeteId
                    && dj.Grupa != null
                    && dj.Grupa.OdgajateljId == odgajatelj.Id);

            if (dijete == null) return NotFound();

            var provjera = await ProvjeriDozvoluUnosaAktivnosti(DijeteId, odabraniDatum);

            if (!provjera.Dozvoljeno)
            {
                TempData["Greska"] = provjera.Poruka;

                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            static bool ImaUnosVremena(string? sati, string? minute) =>
                !string.IsNullOrWhiteSpace(sati) || !string.IsNullOrWhiteSpace(minute);

            static bool TryParseVrijeme(string? satiText, string? minuteText, out TimeSpan vrijeme)
            {
                vrijeme = TimeSpan.Zero;

                if (!int.TryParse(satiText, out var sati) || !int.TryParse(minuteText, out var minute))
                    return false;

                if (sati < 0 || sati > 23 || minute < 0 || minute > 59)
                    return false;

                vrijeme = new TimeSpan(sati, minute, 0);
                return true;
            }

            IActionResult VratiNaEvidencijuSaGreskom(string poruka)
            {
                TempData["Greska"] = poruka;
                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            var imaPocetakSpavanja = ImaUnosVremena(SpavanjePocetakSati, SpavanjePocetakMinuta);
            var imaKrajSpavanja = ImaUnosVremena(SpavanjeKrajSati, SpavanjeKrajMinuta);
            TimeSpan? pocetakSpavanja = null;
            TimeSpan? krajSpavanja = null;

            if (imaPocetakSpavanja || imaKrajSpavanja)
            {
                if (!imaPocetakSpavanja || !imaKrajSpavanja)
                {
                    return VratiNaEvidencijuSaGreskom("Unesite i početak i kraj spavanja.");
                }

                if (!TryParseVrijeme(SpavanjePocetakSati, SpavanjePocetakMinuta, out var pocetak)
                    || !TryParseVrijeme(SpavanjeKrajSati, SpavanjeKrajMinuta, out var kraj))
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja nije ispravno uneseno.");
                }

                var najranijeSpavanje = new TimeSpan(8, 0, 0);
                var najkasnijeSpavanje = new TimeSpan(16, 0, 0);

                if (pocetak < najranijeSpavanje || pocetak > najkasnijeSpavanje
                    || kraj < najranijeSpavanje || kraj > najkasnijeSpavanje)
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja mora biti između 08:00 i 16:00.");
                }

                if (kraj <= pocetak)
                {
                    return VratiNaEvidencijuSaGreskom("Kraj spavanja mora biti poslije početka spavanja.");
                }

                pocetakSpavanja = pocetak;
                krajSpavanja = kraj;
            }

            // Pronađi ili kreiraj izvještaj za taj dan (upsert)
            var izvjestaj = await _context.DnevniIzvjestaji
                .FirstOrDefaultAsync(i => i.DijeteId == DijeteId
                    && i.Datum.Date == odabraniDatum);

            if (izvjestaj == null)
            {
                izvjestaj = new DnevniIzvjestaj
                {
                    DijeteId = DijeteId,
                    Datum = odabraniDatum,
                    DatumKreiranja = DateTime.Now
                };
                _context.DnevniIzvjestaji.Add(izvjestaj);
            }

            // Parsiraj status obroka (vrijednost iz radio dugmadi je int)
            StatusObroka ParseStatus(string? val) =>
                int.TryParse(val, out int i) && Enum.IsDefined(typeof(StatusObroka), i)
                    ? (StatusObroka)i
                    : StatusObroka.NIJE_POJEDENO;

            // Obroci: tekst (šta se jelo) + status (koliko je dijete pojelo)
            izvjestaj.Dorucak = (DorucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusDorucka = ParseStatus(StatusDorucka);
            izvjestaj.Rucak = (RucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusRucka = ParseStatus(StatusRucka);

            // Vrijeme spavanja je već validirano iznad.
            // Ako se ne unese ništa, spavanje ostaje prazno i minute se postavljaju na 0.
            izvjestaj.VrijemeDolaska = pocetakSpavanja;
            izvjestaj.VrijemeOdlaska = krajSpavanja;
            izvjestaj.SpavanjeMinuta = pocetakSpavanja.HasValue && krajSpavanja.HasValue
                ? (int)(krajSpavanja.Value - pocetakSpavanja.Value).TotalMinutes
                : 0;

            izvjestaj.NapomenaAktivnosti = Napomena ?? string.Empty;

            await _context.SaveChangesAsync();

            TempData["Uspjeh"] = "Aktivnosti su uspješno sačuvane.";
            return RedirectToAction(nameof(EvidencijaAktivnosti), new
            {
                dijeteId = DijeteId,
                datum = odabraniDatum.ToString("yyyy-MM-dd")
            });
        }

        private static readonly TimeSpan NajranijeSpavanje = new(8, 0, 0);
        private static readonly TimeSpan NajkasnijeSpavanje = new(16, 0, 0);

        // Code tuning 2: granice spavanja izracunate samo jednom
        [NonAction]
        public async Task<IActionResult> SacuvajAktivnosti2(
            int DijeteId,
            string Datum,
            string? DorucakTekst,
            string? StatusDorucka,
            string? RucakTekst,
            string? StatusRucka,
            string? SpavanjePocetakSati,
            string? SpavanjePocetakMinuta,
            string? SpavanjeKrajSati,
            string? SpavanjeKrajMinuta,
            string? Napomena)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Unauthorized();

            var odgajatelj = await _context.Odgajatelji
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);

            if (odgajatelj == null) return Forbid();

            if (!DateTime.TryParse(Datum, out var odabraniDatum))
                odabraniDatum = DateTime.Today;

            odabraniDatum = odabraniDatum.Date;

            // Provjeri da li dijete pripada grupi ovog odgajatelja
            var dijete = await _context.Djeca
                .Include(dj => dj.Grupa)
                .FirstOrDefaultAsync(dj => dj.Id == DijeteId
                    && dj.Grupa != null
                    && dj.Grupa.OdgajateljId == odgajatelj.Id);

            if (dijete == null) return NotFound();

            var provjera = await ProvjeriDozvoluUnosaAktivnosti(DijeteId, odabraniDatum);

            if (!provjera.Dozvoljeno)
            {
                TempData["Greska"] = provjera.Poruka;

                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            static bool ImaUnosVremena(string? sati, string? minute) =>
                !string.IsNullOrWhiteSpace(sati) || !string.IsNullOrWhiteSpace(minute);

            static bool TryParseVrijeme(string? satiText, string? minuteText, out TimeSpan vrijeme)
            {
                vrijeme = TimeSpan.Zero;

                if (!int.TryParse(satiText, out var sati) || !int.TryParse(minuteText, out var minute))
                    return false;

                if (sati < 0 || sati > 23 || minute < 0 || minute > 59)
                    return false;

                vrijeme = new TimeSpan(sati, minute, 0);
                return true;
            }

            IActionResult VratiNaEvidencijuSaGreskom(string poruka)
            {
                TempData["Greska"] = poruka;
                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            var imaPocetakSpavanja = ImaUnosVremena(SpavanjePocetakSati, SpavanjePocetakMinuta);
            var imaKrajSpavanja = ImaUnosVremena(SpavanjeKrajSati, SpavanjeKrajMinuta);
            TimeSpan? pocetakSpavanja = null;
            TimeSpan? krajSpavanja = null;

            if (imaPocetakSpavanja || imaKrajSpavanja)
            {
                if (!imaPocetakSpavanja || !imaKrajSpavanja)
                {
                    return VratiNaEvidencijuSaGreskom("Unesite i početak i kraj spavanja.");
                }

                if (!TryParseVrijeme(SpavanjePocetakSati, SpavanjePocetakMinuta, out var pocetak)
                    || !TryParseVrijeme(SpavanjeKrajSati, SpavanjeKrajMinuta, out var kraj))
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja nije ispravno uneseno.");
                }

                if (pocetak < NajranijeSpavanje || pocetak > NajkasnijeSpavanje
                    || kraj < NajranijeSpavanje || kraj > NajkasnijeSpavanje)
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja mora biti između 08:00 i 16:00.");
                }

                if (kraj <= pocetak)
                {
                    return VratiNaEvidencijuSaGreskom("Kraj spavanja mora biti poslije početka spavanja.");
                }

                pocetakSpavanja = pocetak;
                krajSpavanja = kraj;
            }

            // Pronađi ili kreiraj izvještaj za taj dan (upsert)
            var izvjestaj = await _context.DnevniIzvjestaji
                .FirstOrDefaultAsync(i => i.DijeteId == DijeteId
                    && i.Datum.Date == odabraniDatum);

            if (izvjestaj == null)
            {
                izvjestaj = new DnevniIzvjestaj
                {
                    DijeteId = DijeteId,
                    Datum = odabraniDatum,
                    DatumKreiranja = DateTime.Now
                };
                _context.DnevniIzvjestaji.Add(izvjestaj);
            }

            // Parsiraj status obroka (vrijednost iz radio dugmadi je int)
            StatusObroka ParseStatus(string? val) =>
                int.TryParse(val, out int i) && Enum.IsDefined(typeof(StatusObroka), i)
                    ? (StatusObroka)i
                    : StatusObroka.NIJE_POJEDENO;

            // Obroci: tekst (šta se jelo) + status (koliko je dijete pojelo)
            izvjestaj.Dorucak = (DorucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusDorucka = ParseStatus(StatusDorucka);
            izvjestaj.Rucak = (RucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusRucka = ParseStatus(StatusRucka);

            // Vrijeme spavanja je već validirano iznad.
            // Ako se ne unese ništa, spavanje ostaje prazno i minute se postavljaju na 0.
            izvjestaj.VrijemeDolaska = pocetakSpavanja;
            izvjestaj.VrijemeOdlaska = krajSpavanja;
            izvjestaj.SpavanjeMinuta = pocetakSpavanja.HasValue && krajSpavanja.HasValue
                ? (int)(krajSpavanja.Value - pocetakSpavanja.Value).TotalMinutes
                : 0;

            izvjestaj.NapomenaAktivnosti = Napomena ?? string.Empty;

            await _context.SaveChangesAsync();

            TempData["Uspjeh"] = "Aktivnosti su uspješno sačuvane.";
            return RedirectToAction(nameof(EvidencijaAktivnosti), new
            {
                dijeteId = DijeteId,
                datum = odabraniDatum.ToString("yyyy-MM-dd")
            });
        }

        // Code tuning 3: upit dohvata samo tipove dogadjaja, bez entiteta i sortiranja
        [NonAction]
        public async Task<IActionResult> SacuvajAktivnosti3(
            int DijeteId,
            string Datum,
            string? DorucakTekst,
            string? StatusDorucka,
            string? RucakTekst,
            string? StatusRucka,
            string? SpavanjePocetakSati,
            string? SpavanjePocetakMinuta,
            string? SpavanjeKrajSati,
            string? SpavanjeKrajMinuta,
            string? Napomena)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Unauthorized();

            var odgajatelj = await _context.Odgajatelji
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);

            if (odgajatelj == null) return Forbid();

            if (!DateTime.TryParse(Datum, out var odabraniDatum))
                odabraniDatum = DateTime.Today;

            odabraniDatum = odabraniDatum.Date;

            // Provjeri da li dijete pripada grupi ovog odgajatelja
            var dijete = await _context.Djeca
                .Include(dj => dj.Grupa)
                .FirstOrDefaultAsync(dj => dj.Id == DijeteId
                    && dj.Grupa != null
                    && dj.Grupa.OdgajateljId == odgajatelj.Id);

            if (dijete == null) return NotFound();

            var provjera = await ProvjeriDozvoluUnosaAktivnosti3(DijeteId, odabraniDatum);

            if (!provjera.Dozvoljeno)
            {
                TempData["Greska"] = provjera.Poruka;

                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            static bool ImaUnosVremena(string? sati, string? minute) =>
                !string.IsNullOrWhiteSpace(sati) || !string.IsNullOrWhiteSpace(minute);

            static bool TryParseVrijeme(string? satiText, string? minuteText, out TimeSpan vrijeme)
            {
                vrijeme = TimeSpan.Zero;

                if (!int.TryParse(satiText, out var sati) || !int.TryParse(minuteText, out var minute))
                    return false;

                if (sati < 0 || sati > 23 || minute < 0 || minute > 59)
                    return false;

                vrijeme = new TimeSpan(sati, minute, 0);
                return true;
            }

            IActionResult VratiNaEvidencijuSaGreskom(string poruka)
            {
                TempData["Greska"] = poruka;
                return RedirectToAction(nameof(EvidencijaAktivnosti), new
                {
                    dijeteId = DijeteId,
                    datum = odabraniDatum.ToString("yyyy-MM-dd")
                });
            }

            var imaPocetakSpavanja = ImaUnosVremena(SpavanjePocetakSati, SpavanjePocetakMinuta);
            var imaKrajSpavanja = ImaUnosVremena(SpavanjeKrajSati, SpavanjeKrajMinuta);
            TimeSpan? pocetakSpavanja = null;
            TimeSpan? krajSpavanja = null;

            if (imaPocetakSpavanja || imaKrajSpavanja)
            {
                if (!imaPocetakSpavanja || !imaKrajSpavanja)
                {
                    return VratiNaEvidencijuSaGreskom("Unesite i početak i kraj spavanja.");
                }

                if (!TryParseVrijeme(SpavanjePocetakSati, SpavanjePocetakMinuta, out var pocetak)
                    || !TryParseVrijeme(SpavanjeKrajSati, SpavanjeKrajMinuta, out var kraj))
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja nije ispravno uneseno.");
                }

                if (pocetak < NajranijeSpavanje || pocetak > NajkasnijeSpavanje
                    || kraj < NajranijeSpavanje || kraj > NajkasnijeSpavanje)
                {
                    return VratiNaEvidencijuSaGreskom("Vrijeme spavanja mora biti između 08:00 i 16:00.");
                }

                if (kraj <= pocetak)
                {
                    return VratiNaEvidencijuSaGreskom("Kraj spavanja mora biti poslije početka spavanja.");
                }

                pocetakSpavanja = pocetak;
                krajSpavanja = kraj;
            }

            // Pronađi ili kreiraj izvještaj za taj dan (upsert)
            var izvjestaj = await _context.DnevniIzvjestaji
                .FirstOrDefaultAsync(i => i.DijeteId == DijeteId
                    && i.Datum.Date == odabraniDatum);

            if (izvjestaj == null)
            {
                izvjestaj = new DnevniIzvjestaj
                {
                    DijeteId = DijeteId,
                    Datum = odabraniDatum,
                    DatumKreiranja = DateTime.Now
                };
                _context.DnevniIzvjestaji.Add(izvjestaj);
            }

            // Parsiraj status obroka (vrijednost iz radio dugmadi je int)
            StatusObroka ParseStatus(string? val) =>
                int.TryParse(val, out int i) && Enum.IsDefined(typeof(StatusObroka), i)
                    ? (StatusObroka)i
                    : StatusObroka.NIJE_POJEDENO;

            // Obroci: tekst (šta se jelo) + status (koliko je dijete pojelo)
            izvjestaj.Dorucak = (DorucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusDorucka = ParseStatus(StatusDorucka);
            izvjestaj.Rucak = (RucakTekst ?? string.Empty).Trim();
            izvjestaj.StatusRucka = ParseStatus(StatusRucka);

            // Vrijeme spavanja je već validirano iznad.
            // Ako se ne unese ništa, spavanje ostaje prazno i minute se postavljaju na 0.
            izvjestaj.VrijemeDolaska = pocetakSpavanja;
            izvjestaj.VrijemeOdlaska = krajSpavanja;
            izvjestaj.SpavanjeMinuta = pocetakSpavanja.HasValue && krajSpavanja.HasValue
                ? (int)(krajSpavanja.Value - pocetakSpavanja.Value).TotalMinutes
                : 0;

            izvjestaj.NapomenaAktivnosti = Napomena ?? string.Empty;

            await _context.SaveChangesAsync();

            TempData["Uspjeh"] = "Aktivnosti su uspješno sačuvane.";
            return RedirectToAction(nameof(EvidencijaAktivnosti), new
            {
                dijeteId = DijeteId,
                datum = odabraniDatum.ToString("yyyy-MM-dd")
            });
        }

        private async Task<(bool Dozvoljeno, string Poruka)> ProvjeriDozvoluUnosaAktivnosti3(int dijeteId, DateTime datum)
        {
            var tipovi = await _context.EvidencijeDolaskaOdlaska
                .Where(e => e.DijeteId == dijeteId
                    && e.StatusEvidencije == StatusEvidencije.EVIDENTIRANO
                    && e.VrijemeDogadjaja.Date == datum.Date)
                .Select(e => e.TipDogadjaja)
                .Distinct()
                .ToListAsync();

            if (!tipovi.Contains(TipDogadjaja.DOLAZAK))
            {
                return (false, "Nije moguće unositi aktivnosti jer dolazak djeteta nije evidentiran za odabrani dan.");
            }

            if (tipovi.Contains(TipDogadjaja.ODLAZAK))
            {
                return (false, "Aktivnosti za ovaj dan su zaključane jer je odlazak djeteta već evidentiran.");
            }

            return (true, string.Empty);
        }

        // Refaktoring (poslije code tuninga): Extract Method, Introduce Guard Clause,
        // Remove Duplicate Code. Polazna verzija je SacuvajAktivnosti3.
        [NonAction]
        public async Task<IActionResult> SacuvajAktivnostiRefaktorisana(
            int DijeteId,
            string Datum,
            string? DorucakTekst,
            string? StatusDorucka,
            string? RucakTekst,
            string? StatusRucka,
            string? SpavanjePocetakSati,
            string? SpavanjePocetakMinuta,
            string? SpavanjeKrajSati,
            string? SpavanjeKrajMinuta,
            string? Napomena)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Unauthorized();

            var odgajatelj = await _context.Odgajatelji
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);
            if (odgajatelj == null) return Forbid();

            var odabraniDatum = OdrediDatum(Datum);

            var dijete = await DohvatiDijeteOdgajatelja(DijeteId, odgajatelj.Id);
            if (dijete == null) return NotFound();

            var provjera = await ProvjeriDozvoluUnosaAktivnosti3(DijeteId, odabraniDatum);
            if (!provjera.Dozvoljeno)
                return VratiNaEvidenciju(DijeteId, odabraniDatum, "Greska", provjera.Poruka);

            var spavanje = ObradiSpavanje(
                SpavanjePocetakSati, SpavanjePocetakMinuta, SpavanjeKrajSati, SpavanjeKrajMinuta);
            if (spavanje.Greska != null)
                return VratiNaEvidenciju(DijeteId, odabraniDatum, "Greska", spavanje.Greska);

            var izvjestaj = await PronadjiIliKreirajIzvjestaj(DijeteId, odabraniDatum);
            PopuniObroke(izvjestaj, DorucakTekst, StatusDorucka, RucakTekst, StatusRucka);
            PopuniSpavanje(izvjestaj, spavanje.Pocetak, spavanje.Kraj);
            izvjestaj.NapomenaAktivnosti = Napomena ?? string.Empty;

            await _context.SaveChangesAsync();

            return VratiNaEvidenciju(DijeteId, odabraniDatum, "Uspjeh", "Aktivnosti su uspješno sačuvane.");
        }

        private static DateTime OdrediDatum(string datum) =>
            DateTime.TryParse(datum, out var odabrani) ? odabrani.Date : DateTime.Today;

        private Task<Dijete?> DohvatiDijeteOdgajatelja(int dijeteId, int odgajateljId) =>
            _context.Djeca
                .Include(dj => dj.Grupa)
                .FirstOrDefaultAsync(dj => dj.Id == dijeteId
                    && dj.Grupa != null
                    && dj.Grupa.OdgajateljId == odgajateljId);

        private IActionResult VratiNaEvidenciju(int dijeteId, DateTime datum, string kljuc, string poruka)
        {
            TempData[kljuc] = poruka;
            return RedirectToAction(nameof(EvidencijaAktivnosti), new
            {
                dijeteId,
                datum = datum.ToString("yyyy-MM-dd")
            });
        }

        private static (string? Greska, TimeSpan? Pocetak, TimeSpan? Kraj) ObradiSpavanje(
            string? pocetakSati, string? pocetakMinute, string? krajSati, string? krajMinute)
        {
            var imaPocetak = ImaUnos(pocetakSati, pocetakMinute);
            var imaKraj = ImaUnos(krajSati, krajMinute);

            if (!imaPocetak && !imaKraj)
                return (null, null, null);

            if (!imaPocetak || !imaKraj)
                return ("Unesite i početak i kraj spavanja.", null, null);

            if (!PokusajParsiratiVrijeme(pocetakSati, pocetakMinute, out var pocetak)
                || !PokusajParsiratiVrijeme(krajSati, krajMinute, out var kraj))
                return ("Vrijeme spavanja nije ispravno uneseno.", null, null);

            if (!JeURasponuSpavanja(pocetak) || !JeURasponuSpavanja(kraj))
                return ("Vrijeme spavanja mora biti između 08:00 i 16:00.", null, null);

            if (kraj <= pocetak)
                return ("Kraj spavanja mora biti poslije početka spavanja.", null, null);

            return (null, pocetak, kraj);
        }

        private static bool ImaUnos(string? sati, string? minute) =>
            !string.IsNullOrWhiteSpace(sati) || !string.IsNullOrWhiteSpace(minute);

        private static bool PokusajParsiratiVrijeme(string? satiText, string? minuteText, out TimeSpan vrijeme)
        {
            vrijeme = TimeSpan.Zero;

            if (!int.TryParse(satiText, out var sati) || !int.TryParse(minuteText, out var minute))
                return false;

            if (sati < 0 || sati > 23 || minute < 0 || minute > 59)
                return false;

            vrijeme = new TimeSpan(sati, minute, 0);
            return true;
        }

        private static bool JeURasponuSpavanja(TimeSpan vrijeme) =>
            vrijeme >= NajranijeSpavanje && vrijeme <= NajkasnijeSpavanje;

        private async Task<DnevniIzvjestaj> PronadjiIliKreirajIzvjestaj(int dijeteId, DateTime datum)
        {
            var izvjestaj = await _context.DnevniIzvjestaji
                .FirstOrDefaultAsync(i => i.DijeteId == dijeteId && i.Datum.Date == datum);

            if (izvjestaj != null) return izvjestaj;

            izvjestaj = new DnevniIzvjestaj
            {
                DijeteId = dijeteId,
                Datum = datum,
                DatumKreiranja = DateTime.Now
            };
            _context.DnevniIzvjestaji.Add(izvjestaj);
            return izvjestaj;
        }

        private static void PopuniObroke(DnevniIzvjestaj izvjestaj,
            string? dorucak, string? statusDorucka, string? rucak, string? statusRucka)
        {
            izvjestaj.Dorucak = (dorucak ?? string.Empty).Trim();
            izvjestaj.StatusDorucka = ParsirajStatus(statusDorucka);
            izvjestaj.Rucak = (rucak ?? string.Empty).Trim();
            izvjestaj.StatusRucka = ParsirajStatus(statusRucka);
        }

        private static StatusObroka ParsirajStatus(string? vrijednost) =>
            int.TryParse(vrijednost, out var broj) && Enum.IsDefined(typeof(StatusObroka), broj)
                ? (StatusObroka)broj
                : StatusObroka.NIJE_POJEDENO;

        private static void PopuniSpavanje(DnevniIzvjestaj izvjestaj, TimeSpan? pocetak, TimeSpan? kraj)
        {
            izvjestaj.VrijemeDolaska = pocetak;
            izvjestaj.VrijemeOdlaska = kraj;
            izvjestaj.SpavanjeMinuta = pocetak.HasValue && kraj.HasValue
                ? (int)(kraj.Value - pocetak.Value).TotalMinutes
                : 0;
        }

        [Authorize(Roles = "RODITELJ")]
        public async Task<IActionResult> RoditeljPregled(DateTime? datum, int? dijeteId)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null)
                return RedirectToPage("/Account/Login", new { area = "Identity" });

            var odabraniDatum = datum?.Date ?? DateTime.Today;

            var djeca = await _context.Djeca
                .Include(d => d.Grupa)
                .Where(d => d.RoditeljId == korisnik.Id && d.Aktivno)
                .OrderBy(d => d.ImePrezime)
                .ToListAsync();

            if (!djeca.Any())
            {
                return View(new RoditeljDnevniIzvjestajViewModel
                {
                    Datum = odabraniDatum,
                    Djeca = djeca
                });
            }

            var odabranoDijete = dijeteId.HasValue
                ? djeca.FirstOrDefault(d => d.Id == dijeteId.Value)
                : djeca.First();

            if (odabranoDijete == null)
                return Forbid();

            var izvjestaj = await _context.DnevniIzvjestaji
                .Include(i => i.Dijete)
                    .ThenInclude(d => d.Grupa)
                .FirstOrDefaultAsync(i =>
                    i.DijeteId == odabranoDijete.Id &&
                    i.Datum.Date == odabraniDatum);

            return View(new RoditeljDnevniIzvjestajViewModel
            {
                Datum = odabraniDatum,
                Djeca = djeca,
                OdabraniDijeteId = odabranoDijete.Id,
                Dijete = odabranoDijete,
                Izvjestaj = izvjestaj
            });
        }

        private async Task<(bool Dozvoljeno, string Poruka)> ProvjeriDozvoluUnosaAktivnosti(int dijeteId, DateTime datum)
        {
            var evidencije = await _context.EvidencijeDolaskaOdlaska
                .Where(e => e.DijeteId == dijeteId
                    && e.StatusEvidencije == StatusEvidencije.EVIDENTIRANO
                    && e.VrijemeDogadjaja.Date == datum.Date)
                .OrderBy(e => e.VrijemeDogadjaja)
                .ToListAsync();

            bool imaDolazak = evidencije.Any(e => e.TipDogadjaja == TipDogadjaja.DOLAZAK);
            bool imaOdlazak = evidencije.Any(e => e.TipDogadjaja == TipDogadjaja.ODLAZAK);

            if (!imaDolazak)
            {
                return (false, "Nije moguće unositi aktivnosti jer dolazak djeteta nije evidentiran za odabrani dan.");
            }

            if (imaOdlazak)
            {
                return (false, "Aktivnosti za ovaj dan su zaključane jer je odlazak djeteta već evidentiran.");
            }

            return (true, string.Empty);
        }

        private bool DnevniIzvjestajExists(int id)
        {
            return _context.DnevniIzvjestaji.Any(e => e.Id == id);
        }
    }

    public class RoditeljDnevniIzvjestajViewModel
    {
        public DateTime Datum { get; set; } = DateTime.Today;
        public List<Dijete> Djeca { get; set; } = new();
        public int? OdabraniDijeteId { get; set; }
        public Dijete? Dijete { get; set; }
        public DnevniIzvjestaj? Izvjestaj { get; set; }
    }

    // ─── ViewModel za evidenciju aktivnosti ──────────────────────────────────

    public class EvidencijaAktivnostiViewModel
    {
        public List<Dijete> Djeca { get; set; } = new();
        public int? OdabraniDijeteId { get; set; }
        public DateTime Datum { get; set; } = DateTime.Today;
        public DnevniIzvjestaj? PostojeciIzvjestaj { get; set; }

        // Tekst obroka za prikaz u formi (djetetov vlastiti unos ILI dnevni prijedlog)
        public string DorucakTekst { get; set; } = string.Empty;
        public string RucakTekst { get; set; } = string.Empty;

        // true ako je prikazani tekst samo prijedlog (zadnji uneseni obrok tog dana),
        // a ne vlastiti, već sačuvani unos za ovo dijete
        public bool TekstJePrijedlog { get; set; }

        // Status obroka: -1 = ništa nije odabrano (novi unos), inače 0/1/2
        public int StatusDoruckaVal { get; set; } = -1;
        public int StatusRuckaVal { get; set; } = -1;

        public bool MozeUnositiAktivnosti { get; set; }
        public string? PorukaZakljucavanja { get; set; }

        // Zadržano radi kompatibilnosti sa starim (neaktivnim) pogledom
        // Views/Odgajatelj/EvidencijaAktivnosti.cshtml
        public Dictionary<string, int>? ObrociMap { get; set; }
    }
}