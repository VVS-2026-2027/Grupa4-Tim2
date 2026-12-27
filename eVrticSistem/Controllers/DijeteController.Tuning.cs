using System.Text.RegularExpressions;
using EVrtic.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EVrtic.Controllers
{
    public partial class DijeteController
    {
        [NonAction]
        public async Task<IActionResult> UnosPodatakaTuning1(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = Regex.Replace((vm.ImePrezime ?? string.Empty).Trim(), @"\s+", " ");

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

            var alergijeZaSnimanje = new List<string>();
            var alergijeVidjene = new HashSet<string>();
            var alergijaPredugacka = false;
            var dupliranaAlergija = false;
            if (vm.Alergije != null)
            {
                foreach (var alergija in vm.Alergije)
                {
                    if (string.IsNullOrWhiteSpace(alergija)) continue;

                    var naziv = alergija.Trim();
                    alergijeZaSnimanje.Add(naziv);
                    if (naziv.Length > 100) alergijaPredugacka = true;
                    if (!alergijeVidjene.Add(naziv.ToLower())) dupliranaAlergija = true;
                }
            }

            var bolestiZaSnimanje = new List<string>();
            var bolestiVidjene = new HashSet<string>();
            var bolestPredugacka = false;
            var dupliranaBolest = false;
            if (vm.Bolesti != null)
            {
                foreach (var bolest in vm.Bolesti)
                {
                    if (string.IsNullOrWhiteSpace(bolest)) continue;

                    var naziv = bolest.Trim();
                    bolestiZaSnimanje.Add(naziv);
                    if (naziv.Length > 100) bolestPredugacka = true;
                    if (!bolestiVidjene.Add(naziv.ToLower())) dupliranaBolest = true;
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

        [NonAction]
        public async Task<IActionResult> UnosPodatakaTuning2(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = Regex.Replace((vm.ImePrezime ?? string.Empty).Trim(), @"\s+", " ");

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
                    if (naziv.Length > 100) alergijaPredugacka = true;
                    if (!alergijeVidjene.Add(naziv.ToLower())) dupliranaAlergija = true;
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
                    if (naziv.Length > 100) bolestPredugacka = true;
                    if (!bolestiVidjene.Add(naziv.ToLower())) dupliranaBolest = true;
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

        [NonAction]
        public async Task<IActionResult> UnosPodatakaTuning3(
            UnosPodatakaViewModel vm, bool novaRegistracija = false)
        {
            var korisnik = await _userManager.GetUserAsync(User);
            if (korisnik == null) return Challenge();

            var dijete = await _context.Djeca.Include(d => d.Alergije).Include(d => d.Bolesti)
                .FirstOrDefaultAsync(d => d.Id == vm.DijeteId && d.RoditeljId == korisnik.Id);
            if (dijete == null) return Forbid();

            vm.ImePrezime = NormalizujIme(vm.ImePrezime);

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
                    if (naziv.Length > 100) alergijaPredugacka = true;
                    if (!alergijeVidjene.Add(naziv.ToLower())) dupliranaAlergija = true;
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
                    if (naziv.Length > 100) bolestPredugacka = true;
                    if (!bolestiVidjene.Add(naziv.ToLower())) dupliranaBolest = true;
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

        private static string NormalizujIme(string? ime)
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
    }
}
