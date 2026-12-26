using EVrtic.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EVrtic.Controllers
{
    public partial class DijeteController
    {
        private const int MaksimalnaDuzinaStavkeRefaktor1 = 100;

        [NonAction]
        public async Task<IActionResult> UnosPodatakaRefaktor1(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = NormalizujImeRefaktor1(vm.ImePrezime);

            if (!ImePrezimeImaNajmanjeDvijeRijeciSaVelikimSlovom(vm.ImePrezime))
            {
                ModelState.AddModelError(
                    nameof(vm.ImePrezime),
                    "Ime i prezime djeteta moraju imati najmanje dvije riječi. Svaka riječ mora početi velikim slovom i sadržavati samo slova."
                );
            }

            if (!DatumRodjenjaJeUDozvoljenomRasponu(vm.DatumRodjenja))
            {
                ModelState.AddModelError(
                    nameof(vm.DatumRodjenja),
                    "Datum rođenja mora biti u prošlosti, dijete mora imati najmanje 3 mjeseca i najviše 7 godina."
                );
            }

            var alergijeZaSnimanje = new List<string>(vm.Alergije?.Count ?? 0);
            var alergijeVidjene = new HashSet<string>(vm.Alergije?.Count ?? 0);
            var alergijaPredugacka = false;
            var dupliranaAlergija = false;
            if (vm.Alergije != null)
            {
                foreach (var alergija in vm.Alergije)
                {
                    if (string.IsNullOrWhiteSpace(alergija)) continue;

                    var naziv = alergija.Trim();
                    alergijeZaSnimanje.Add(naziv);
                    if (naziv.Length > MaksimalnaDuzinaStavkeRefaktor1)
                        alergijaPredugacka = true;
                    if (!alergijeVidjene.Add(naziv.ToLower()))
                        dupliranaAlergija = true;
                }
            }

            var bolestiZaSnimanje = new List<string>(vm.Bolesti?.Count ?? 0);
            var bolestiVidjene = new HashSet<string>(vm.Bolesti?.Count ?? 0);
            var bolestPredugacka = false;
            var dupliranaBolest = false;
            if (vm.Bolesti != null)
            {
                foreach (var bolest in vm.Bolesti)
                {
                    if (string.IsNullOrWhiteSpace(bolest)) continue;

                    var naziv = bolest.Trim();
                    bolestiZaSnimanje.Add(naziv);
                    if (naziv.Length > MaksimalnaDuzinaStavkeRefaktor1)
                        bolestPredugacka = true;
                    if (!bolestiVidjene.Add(naziv.ToLower()))
                        dupliranaBolest = true;
                }
            }

            if (alergijaPredugacka)
                ModelState.AddModelError("Alergije", "Svaka alergija može imati najviše 100 slova.");

            if (bolestPredugacka)
                ModelState.AddModelError("Bolesti", "Svaka bolest/stanje može imati najviše 100 slova.");

            if (dupliranaAlergija)
                ModelState.AddModelError("Alergije", "Lista alergija sadrži duplikate.");

            if (dupliranaBolest)
                ModelState.AddModelError("Bolesti", "Lista bolesti sadrži duplikate.");

            if (!ModelState.IsValid)
            {
                ViewData["NovaRegistracija"] = novaRegistracija;
                return View(vm);
            }

            dijete.ImePrezime = vm.ImePrezime.Trim();
            dijete.DatumRodjenja = vm.DatumRodjenja;
            dijete.DodatnaNapomena = vm.DodatnaNapomena?.Trim() ?? string.Empty;

            _context.AlergijeDjece.RemoveRange(dijete.Alergije);
            foreach (var naziv in alergijeZaSnimanje)
                _context.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            _context.BolestiDjece.RemoveRange(dijete.Bolesti);
            foreach (var naziv in bolestiZaSnimanje)
                _context.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            await _context.SaveChangesAsync();
            return RedirectToAction("RoditeljHome", "Home");
        }

        private static string NormalizujImeRefaktor1(string? ime)
        {
            if (string.IsNullOrEmpty(ime)) return string.Empty;

            var pocetak = 0;
            var kraj = ime.Length;
            while (pocetak < kraj && char.IsWhiteSpace(ime[pocetak])) pocetak++;
            while (kraj > pocetak && char.IsWhiteSpace(ime[kraj - 1])) kraj--;

            var duzina = 0;
            var razmakNaCekanju = false;
            for (var indeks = pocetak; indeks < kraj; indeks++)
            {
                if (char.IsWhiteSpace(ime[indeks]))
                {
                    razmakNaCekanju = true;
                }
                else
                {
                    if (razmakNaCekanju && duzina > 0) duzina++;
                    duzina++;
                    razmakNaCekanju = false;
                }
            }

            return string.Create(duzina, (ime, pocetak, kraj), static (rezultat, stanje) =>
            {
                var odrediste = 0;
                var razmakNaCekanju = false;
                for (var indeks = stanje.pocetak; indeks < stanje.kraj; indeks++)
                {
                    var znak = stanje.ime[indeks];
                    if (char.IsWhiteSpace(znak))
                    {
                        razmakNaCekanju = true;
                    }
                    else
                    {
                        if (razmakNaCekanju && odrediste > 0) rezultat[odrediste++] = ' ';
                        rezultat[odrediste++] = znak;
                        razmakNaCekanju = false;
                    }
                }
            });
        }

        [NonAction]
        public async Task<IActionResult> UnosPodatakaRefaktor2(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = NormalizujImeRefaktor1(vm.ImePrezime);

            if (!ImePrezimeImaNajmanjeDvijeRijeciSaVelikimSlovom(vm.ImePrezime))
            {
                ModelState.AddModelError(
                    nameof(vm.ImePrezime),
                    "Ime i prezime djeteta moraju imati najmanje dvije riječi. Svaka riječ mora početi velikim slovom i sadržavati samo slova."
                );
            }

            if (!DatumRodjenjaJeUDozvoljenomRasponu(vm.DatumRodjenja))
            {
                ModelState.AddModelError(
                    nameof(vm.DatumRodjenja),
                    "Datum rođenja mora biti u prošlosti, dijete mora imati najmanje 3 mjeseca i najviše 7 godina."
                );
            }

            var (alergijeZaSnimanje, alergijaPredugacka, dupliranaAlergija) =
                ObradiStavkeRefaktor2(vm.Alergije);

            var (bolestiZaSnimanje, bolestPredugacka, dupliranaBolest) =
                ObradiStavkeRefaktor2(vm.Bolesti);

            if (alergijaPredugacka)
                ModelState.AddModelError("Alergije", "Svaka alergija može imati najviše 100 slova.");

            if (bolestPredugacka)
                ModelState.AddModelError("Bolesti", "Svaka bolest/stanje može imati najviše 100 slova.");

            if (dupliranaAlergija)
                ModelState.AddModelError("Alergije", "Lista alergija sadrži duplikate.");

            if (dupliranaBolest)
                ModelState.AddModelError("Bolesti", "Lista bolesti sadrži duplikate.");

            if (!ModelState.IsValid)
            {
                ViewData["NovaRegistracija"] = novaRegistracija;
                return View(vm);
            }

            dijete.ImePrezime = vm.ImePrezime.Trim();
            dijete.DatumRodjenja = vm.DatumRodjenja;
            dijete.DodatnaNapomena = vm.DodatnaNapomena?.Trim() ?? string.Empty;

            _context.AlergijeDjece.RemoveRange(dijete.Alergije);
            foreach (var naziv in alergijeZaSnimanje)
                _context.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            _context.BolestiDjece.RemoveRange(dijete.Bolesti);
            foreach (var naziv in bolestiZaSnimanje)
                _context.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            await _context.SaveChangesAsync();
            return RedirectToAction("RoditeljHome", "Home");
        }

        private static (List<string> StavkeZaSnimanje, bool Predugacka, bool Duplikat)
            ObradiStavkeRefaktor2(List<string>? stavke)
        {
            var stavkeZaSnimanje = new List<string>(stavke?.Count ?? 0);
            var vidjeneStavke = new HashSet<string>(stavke?.Count ?? 0);
            var predugacka = false;
            var duplikat = false;

            if (stavke == null) return (stavkeZaSnimanje, predugacka, duplikat);

            foreach (var stavka in stavke)
            {
                if (string.IsNullOrWhiteSpace(stavka)) continue;

                var naziv = stavka.Trim();
                stavkeZaSnimanje.Add(naziv);
                if (naziv.Length > MaksimalnaDuzinaStavkeRefaktor1)
                    predugacka = true;
                if (!vidjeneStavke.Add(naziv.ToLower()))
                    duplikat = true;
            }

            return (stavkeZaSnimanje, predugacka, duplikat);
        }

        [NonAction]
        public async Task<IActionResult> UnosPodatakaRefaktor3(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = NormalizujImeRefaktor1(vm.ImePrezime);

            DodajValidacijskeGreskeOsnovnihPodatakaRefaktor3(vm);

            var (alergijeZaSnimanje, alergijaPredugacka, dupliranaAlergija) =
                ObradiStavkeRefaktor2(vm.Alergije);

            var (bolestiZaSnimanje, bolestPredugacka, dupliranaBolest) =
                ObradiStavkeRefaktor2(vm.Bolesti);

            if (alergijaPredugacka)
                ModelState.AddModelError("Alergije", "Svaka alergija može imati najviše 100 slova.");

            if (bolestPredugacka)
                ModelState.AddModelError("Bolesti", "Svaka bolest/stanje može imati najviše 100 slova.");

            if (dupliranaAlergija)
                ModelState.AddModelError("Alergije", "Lista alergija sadrži duplikate.");

            if (dupliranaBolest)
                ModelState.AddModelError("Bolesti", "Lista bolesti sadrži duplikate.");

            if (!ModelState.IsValid)
            {
                ViewData["NovaRegistracija"] = novaRegistracija;
                return View(vm);
            }

            dijete.ImePrezime = vm.ImePrezime.Trim();
            dijete.DatumRodjenja = vm.DatumRodjenja;
            dijete.DodatnaNapomena = vm.DodatnaNapomena?.Trim() ?? string.Empty;

            _context.AlergijeDjece.RemoveRange(dijete.Alergije);
            foreach (var naziv in alergijeZaSnimanje)
                _context.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            _context.BolestiDjece.RemoveRange(dijete.Bolesti);
            foreach (var naziv in bolestiZaSnimanje)
                _context.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            await _context.SaveChangesAsync();
            return RedirectToAction("RoditeljHome", "Home");
        }

        [NonAction]
        public async Task<IActionResult> UnosPodatakaRefaktor4(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = NormalizujImeRefaktor1(vm.ImePrezime);
            DodajValidacijskeGreskeOsnovnihPodatakaRefaktor3(vm);

            var (alergijeZaSnimanje, alergijaPredugacka, dupliranaAlergija) =
                ObradiStavkeRefaktor2(vm.Alergije);
            var (bolestiZaSnimanje, bolestPredugacka, dupliranaBolest) =
                ObradiStavkeRefaktor2(vm.Bolesti);

            if (alergijaPredugacka)
                ModelState.AddModelError("Alergije", "Svaka alergija može imati najviše 100 slova.");
            if (bolestPredugacka)
                ModelState.AddModelError("Bolesti", "Svaka bolest/stanje može imati najviše 100 slova.");
            if (dupliranaAlergija)
                ModelState.AddModelError("Alergije", "Lista alergija sadrži duplikate.");
            if (dupliranaBolest)
                ModelState.AddModelError("Bolesti", "Lista bolesti sadrži duplikate.");

            if (!ModelState.IsValid)
            {
                ViewData["NovaRegistracija"] = novaRegistracija;
                return View(vm);
            }

            await SnimiPodatkeRefaktor4(dijete, vm, alergijeZaSnimanje, bolestiZaSnimanje);
            return RedirectToAction("RoditeljHome", "Home");
        }

        private async Task SnimiPodatkeRefaktor4(
            Dijete dijete,
            UnosPodatakaViewModel vm,
            List<string> alergije,
            List<string> bolesti)
        {
            dijete.ImePrezime = vm.ImePrezime.Trim();
            dijete.DatumRodjenja = vm.DatumRodjenja;
            dijete.DodatnaNapomena = vm.DodatnaNapomena?.Trim() ?? string.Empty;

            _context.AlergijeDjece.RemoveRange(dijete.Alergije);
            foreach (var naziv in alergije)
                _context.AlergijeDjece.Add(new AlergijaDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            _context.BolestiDjece.RemoveRange(dijete.Bolesti);
            foreach (var naziv in bolesti)
                _context.BolestiDjece.Add(new BolestDjeteta { DijeteId = dijete.Id, Naziv = naziv });

            await _context.SaveChangesAsync();
        }

        [NonAction]
        public async Task<IActionResult> UnosPodatakaRefaktor5(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = NormalizujImeRefaktor1(vm.ImePrezime);
            DodajValidacijskeGreskeOsnovnihPodatakaRefaktor3(vm);

            var (alergijeZaSnimanje, alergijaPredugacka, dupliranaAlergija) =
                ObradiStavkeRefaktor2(vm.Alergije);
            var (bolestiZaSnimanje, bolestPredugacka, dupliranaBolest) =
                ObradiStavkeRefaktor2(vm.Bolesti);

            DodajValidacijskeGreskeStavkiRefaktor5(
                alergijaPredugacka,
                dupliranaAlergija,
                bolestPredugacka,
                dupliranaBolest);

            if (!ModelState.IsValid)
            {
                ViewData["NovaRegistracija"] = novaRegistracija;
                return View(vm);
            }

            await SnimiPodatkeRefaktor4(dijete, vm, alergijeZaSnimanje, bolestiZaSnimanje);
            return RedirectToAction("RoditeljHome", "Home");
        }

        private void DodajValidacijskeGreskeStavkiRefaktor5(
            bool alergijaPredugacka,
            bool dupliranaAlergija,
            bool bolestPredugacka,
            bool dupliranaBolest)
        {
            if (alergijaPredugacka)
                ModelState.AddModelError("Alergije", "Svaka alergija može imati najviše 100 slova.");
            if (dupliranaAlergija)
                ModelState.AddModelError("Alergije", "Lista alergija sadrži duplikate.");
            if (bolestPredugacka)
                ModelState.AddModelError("Bolesti", "Svaka bolest/stanje može imati najviše 100 slova.");
            if (dupliranaBolest)
                ModelState.AddModelError("Bolesti", "Lista bolesti sadrži duplikate.");
        }

        private void DodajValidacijskeGreskeOsnovnihPodatakaRefaktor3(UnosPodatakaViewModel vm)
        {
            if (!ImePrezimeImaNajmanjeDvijeRijeciSaVelikimSlovom(vm.ImePrezime))
            {
                ModelState.AddModelError(
                    nameof(vm.ImePrezime),
                    "Ime i prezime djeteta moraju imati najmanje dvije riječi. Svaka riječ mora početi velikim slovom i sadržavati samo slova."
                );
            }

            if (!DatumRodjenjaJeUDozvoljenomRasponu(vm.DatumRodjenja))
            {
                ModelState.AddModelError(
                    nameof(vm.DatumRodjenja),
                    "Datum rođenja mora biti u prošlosti, dijete mora imati najmanje 3 mjeseca i najviše 7 godina."
                );
            }
        }
    }
}
