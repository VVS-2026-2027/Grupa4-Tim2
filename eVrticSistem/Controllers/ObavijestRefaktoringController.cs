using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EVrtic.Data;
using EVrtic.Models;
using EVrtic.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EVrtic.Controllers
{
    // Završna verzija za testiranje i poređenje metrika.
    // Ne registruje se kao dodatni MVC kontroler.
    [NonController]
    public class ObavijestRefaktoringController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Korisnik> _userManager;
        private readonly IEmailService _emailService;

        public ObavijestRefaktoringController(
            ApplicationDbContext context,
            UserManager<Korisnik> userManager,
            IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        public async Task<IActionResult> PosaljiObavijestRefaktorisano(
            PosaljiObavijestInputModel input)
        {
            var korisnik = await _userManager.GetUserAsync(User);

            if (korisnik == null)
            {
                return Unauthorized();
            }

            var odgajatelj = await _context.Odgajatelji
                .Include(o => o.Grupe)
                .FirstOrDefaultAsync(o => o.Id == korisnik.Id);

            if (odgajatelj == null)
            {
                return Forbid();
            }

            var primaoci = await OdrediPrimaoceAsync(
                input.Prima,
                odgajatelj);

            if (primaoci.Count == 0)
            {
                TempData["Greska"] =
                    "Nema roditelja koji se mogu obavijestiti.";

                return PreusmjeriNaObavijesti();
            }

            await SpremiObavijestiAsync(input, odgajatelj.Id, primaoci);

            if (input.PutemEmaila)
            {
                var rezultat = await PosaljiEmailoveAsync(
                    input,
                    odgajatelj.ImePrezime,
                    primaoci);

                TempData["Uspjeh"] = NapraviPorukuSlanja(
                    rezultat.Poslano,
                    rezultat.Neuspjelo);
            }
            else
            {
                TempData["Uspjeh"] = "Obavijest uspješno poslana.";
            }

            return PreusmjeriNaObavijesti();
        }

        // Extract Method: izdvojen izbor primalaca.
        private async Task<List<ObavijestPrimalacPodaci>>
            OdrediPrimaoceAsync(string? prima, Odgajatelj odgajatelj)
        {
            if (prima == "svi")
            {
                return await ProjektujPrimaoce(_context.Roditelji)
                    .ToListAsync();
            }

            var mojeGrupe = odgajatelj.Grupe
                .Select(g => g.Id)
                .ToList();

            if (prima != null && prima.StartsWith("grupa:"))
            {
                if (!int.TryParse(
                    prima.Substring("grupa:".Length),
                    out int grupaId))
                {
                    return new List<ObavijestPrimalacPodaci>();
                }

                if (!mojeGrupe.Contains(grupaId))
                {
                    return new List<ObavijestPrimalacPodaci>();
                }

                var roditeljiGrupe = _context.Djeca
                    .Where(d =>
                        d.GrupaId == grupaId &&
                        d.Roditelj != null)
                    .Select(d => d.Roditelj!)
                    .Distinct();

                return await ProjektujPrimaoce(roditeljiGrupe)
                    .ToListAsync();
            }

            var roditeljiMojihGrupa = _context.Djeca
                .Where(d =>
                    d.GrupaId.HasValue &&
                    mojeGrupe.Contains(d.GrupaId.Value) &&
                    d.Roditelj != null)
                .Select(d => d.Roditelj!)
                .Distinct();

            return await ProjektujPrimaoce(roditeljiMojihGrupa)
                .ToListAsync();
        }

        // Extract Method: uklonjeno ponavljanje iste projekcije.
        private static IQueryable<ObavijestPrimalacPodaci>
            ProjektujPrimaoce(IQueryable<Roditelj> roditelji)
        {
            return roditelji
                .AsNoTracking()
                .Select(r => new ObavijestPrimalacPodaci
                {
                    Id = r.Id,
                    ImePrezime = r.ImePrezime,
                    Email = r.Email
                });
        }

        // Extract Method: izdvojeno kreiranje i spremanje zapisa.
        private async Task SpremiObavijestiAsync(
            PosaljiObavijestInputModel input,
            int odgajateljId,
            IReadOnlyCollection<ObavijestPrimalacPodaci> primaoci)
        {
            // Izvorni složeni izraz daje isti rezultat:
            // EMAIL ako je PutemEmaila true, inače APLIKACIJA.
            var kanal = input.PutemEmaila
                ? KanalSlanja.EMAIL
                : KanalSlanja.APLIKACIJA;

            var trenutak = DateTime.Now;
            var naslov = input.Naslov ?? string.Empty;
            var sadrzaj = input.Poruka ?? string.Empty;

            foreach (var roditelj in primaoci)
            {
                _context.Obavijesti.Add(new Obavijest
                {
                    Naslov = naslov,
                    Sadrzaj = sadrzaj,
                    DatumKreiranja = trenutak,
                    DatumSlanja = trenutak,
                    KanalSlanja = kanal,
                    StatusObavijesti = StatusObavijesti.POSLANA,
                    RoditeljId = roditelj.Id,
                    OdgajateljId = odgajateljId
                });
            }

            await _context.SaveChangesAsync();
        }

        // Extract Method: izdvojeno slanje i brojanje ishoda.
        private async Task<(int Poslano, int Neuspjelo)>
            PosaljiEmailoveAsync(
                PosaljiObavijestInputModel input,
                string imeOdgajatelja,
                IReadOnlyCollection<ObavijestPrimalacPodaci> primaoci)
        {
            int poslano = 0;
            int neuspjelo = 0;

            var subject = $"[eVrtić] {input.Naslov}";

            var zajednickiDio =
                $"{input.Poruka}\n\n" +
                $"Lijep pozdrav,\n" +
                $"{imeOdgajatelja}\n" +
                $"— Vaš odgajatelj u eVrtiću";

            foreach (var roditelj in primaoci)
            {
                if (string.IsNullOrWhiteSpace(roditelj.Email))
                {
                    neuspjelo++;
                    continue;
                }

                var body =
                    $"Poštovani roditelju {roditelj.ImePrezime},\n\n" +
                    zajednickiDio;

                var uspjeh = await _emailService.SendAsync(
                    roditelj.Email,
                    subject,
                    body);

                if (uspjeh)
                {
                    poslano++;
                }
                else
                {
                    neuspjelo++;
                }
            }

            return (poslano, neuspjelo);
        }

        // Extract Method: izdvojeno formiranje završne poruke.
        private static string NapraviPorukuSlanja(
            int poslano,
            int neuspjelo)
        {
            if (poslano > 0)
            {
                return
                    $"Obavijest poslana. Email dostavljen na {poslano} adresa."
                    + (neuspjelo > 0
                        ? $" ({neuspjelo} adresa nije bilo moguće obavijestiti emailom.)"
                        : "");
            }

            return
                "Obavijest poslana putem aplikacije."
                + (neuspjelo > 0
                    ? " (Email slanje nije uspjelo ni za jednu adresu.)"
                    : "");
        }

        private RedirectToActionResult PreusmjeriNaObavijesti()
        {
            return RedirectToAction(
                nameof(ObavijestController.OdgajateljObavijesti));
        }
    }
}