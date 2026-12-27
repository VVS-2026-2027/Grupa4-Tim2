# VVS – Projektni zadatak, II dio

**Član:** Zuhra Ramčilović (Član 4)  
**Repozitorij:** VVS-2026-2027/Grupa4-Tim2  
**Radna grana:** `projekat-2-Zuhra` (predaja: `projekat-2`)  
**Originalna metoda:** `SacuvajAktivnosti`  
**Datoteka:** `eVrticSistem/Controllers/DnevniIzvjestajController.cs`  
**Commit početnog stanja:** `939da45`

## 1. Odabrana metoda i obrazloženje

- **Poslovna svrha:** odgajatelj sprema dnevne aktivnosti djeteta (obroci, spavanje, napomena).
- **Ulazi:** ID djeteta, datum, tekst i status doručka i ručka, početak i kraj spavanja (sati i minute), napomena.
- **Izlazi:** `Unauthorized`, `Forbid`, `NotFound` ili preusmjerenje s porukom o grešci ili uspjehu.
- **Zavisnosti:** `ApplicationDbContext`, `UserManager<Korisnik>`, `TempData`.
- **Uslovi i proračun:** provjere pristupa, dozvole unosa, formata i raspona vremena; računanje minuta spavanja; kreiranje ili ažuriranje izvještaja.
- **Pripremna izmjena:** metoda nije imala eksplicitnu petlju, pa je prije početnih metrika `.Any` u `ImaUnosVremena` zamijenjen ekvivalentnim `foreach`. Ovo nije tuning. Postojećih 508 testova prošlo je i nakon izmjene.

## 2. Kontrolni graf i McCabe

Odluke: P1 korisnik, P2 odgajatelj, P3 datum, P4 dijete, P5 dozvola, P6 uneseno spavanje, P7 potpun unos, P8 format, P9 raspon, P10 redoslijed, P11 postoji li izvještaj, P12 računanje minuta. Složeni uslovi prikazani su kao jedan čvor.

**N = 34, E = 45, V(G) = E − N + 2 = 13**

Petlja u `ImaUnosVremena` ima zaseban graf: N = 6, E = 7, V(G) = 3.

| Put | Ishod | Test |
|---|---|---|
| 1 | P1 = T | WB-01 |
| 2 | P2 = T | WB-02 |
| 3 | P4 = T | WB-03 |
| 4 | P5 = T | WB-04 |
| 5 | P6 = F, novi izvještaj | WB-07 |
| 6 | P7 = T | WB-08 |
| 7 | P8 = T | WB-09 |
| 8 | P9 = T | WB-10 |
| 9 | P10 = T | WB-11 |
| 10 | uspješno spavanje, P12 = T | WB-12 |
| 11 | P3 = T | WB-06 |
| 12 | P11 = F | WB-13 |

Ostvarivih nezavisnih puteva je 12, iako je V(G) = 13: P12 zavisi od P6, pa trinaesti put nije izvodiv.

**Poređenje s Visual Studijom:** Code Metrics daje McCabe **36**, jer broji i lokalne funkcije, lambda izraze i svaki operator `||`, `&&`, `??`.

| Izvor | Odluke |
|---|---:|
| `if` i ternarni operator u glavnoj metodi | 12 |
| Dodatni `\|\|`, `&&`, `??` u glavnoj metodi | 10 |
| `ImaUnosVremena` | 2 |
| `TryParseVrijeme` | 6 |
| `ParseStatus` | 2 |
| `&&` u lambda izrazima | 3 |
| **Ukupno + 1** | **36** |

## 3. White-box testovi

MSTest, EF Core InMemory (nova baza za svaki test) i Moq za `UserManager`. Koristi se postojeća pomoćna klasa `BelmaTestPomocne`. Testovi su u `eVrticSistem.Tests/Projekat2Zuhra/SacuvajAktivnostiWhiteBoxTests.cs`, s komentarom o tehnici iznad svakog.

| ID | Tehnika | Cilj | Ulaz / priprema | Očekivano | Test metoda |
|---|---|---|---|---|---|
| WB-01 | basis path | P1 = T | nema korisnika | Unauthorized | BezKorisnika_VracaUnauthorized |
| WB-02 | basis path | P2 = T | nije odgajatelj | Forbid | NijeOdgajatelj_VracaForbid |
| WB-03 | basis path | P4 = T | dijete ne postoji | NotFound | DijeteNijeUGrupi_VracaNotFound |
| WB-04 | branch | P5 = T | nema dolaska | greška | BezDolaska_OdbijaUnos |
| WB-05 | branch | P5 = T | evidentiran odlazak | greška | NakonOdlaska_OdbijaUnos |
| WB-06 | branch, data-flow | P3 = T | neispravan datum | današnji datum | NeispravanDatum_KoristiDanasnji |
| WB-07 | loop, MC/DC | P6 = F | prazna vremena | 0 minuta | BezSpavanja_KreiraIzvjestajSaNulaMinuta |
| WB-08 | loop, MC/DC | P7 = T | samo dio unosa | greška | SamoJednaStranaSpavanja_OdbijaUnos |
| WB-09 | condition | P8 = T | neispravni sati ili minute | greška | NeispravanFormat_OdbijaUnos |
| WB-10 | MC/DC | P9 = T | po jedna granica prekršena | greška | VanRaspona_OdbijaUnos |
| WB-11 | branch, granična | P10 = T | kraj ≤ početak | greška | KrajNijePoslijePocetka_OdbijaUnos |
| WB-12 | basis path, data-flow | P12 = T | 09:00–10:30, 08:00–16:00 | 90 i 480 minuta | IspravnoSpavanje_RacunaMinute |
| WB-13 | branch, data-flow | P11 = F | dva unosa | jedan ažuriran zapis | PonovljeniUnos_AzuriraBezDuplikata |
| WB-14 | condition | parsiranje statusa | tekst, 99, null, ispravan | odgovarajući status | StatusObroka_SeParsira |
| WB-15 | branch | operatori `??` | null tekstovi | prazan string | NullTekstovi_SpremajuPrazanString |

15 test metoda daje 33 slučaja. Isti slučajevi izvršeni su za original, tri tuning verzije i refaktorisanu verziju: **165 testova**.

**Loop testing:** petlja uvijek prima dva elementa, pa nula iteracija nije dostižna. Pokriven je izlaz u prvoj iteraciji, u drugoj i prolaz bez pogotka.

![Rezultat testova nakon tuninga](Screenshot%202026-12-25%20011256.png)

## 4. Code tuning

| Verzija | Metoda | Tehnika |
|---|---|---|
| 0 | `SacuvajAktivnosti` | original |
| 1 | `SacuvajAktivnosti1` | uklanjanje alokacije `params` niza |
| 2 | `SacuvajAktivnosti2` | granice spavanja kao `static readonly` (uključuje 1) |
| 3 | `SacuvajAktivnosti3` | upit dohvata samo tipove događaja, bez entiteta i sortiranja (uključuje 1 i 2) |

| Verzija | Vrijeme, 100 (µs) | Alocirano, 100 (KB) | Vrijeme, 1000 (µs) | Alocirano, 1000 (KB) | McCabe | MI |
|---|---:|---:|---:|---:|---:|---:|
| 0 | 502,1 | 122,50 | 1048,2 | 523,50 | 36 | 31 |
| 1 | 739,9 | 122,28 | 819,7 | 523,52 | 35 | 32 |
| 2 | 390,0 | 122,46 | 1058,0 | 523,18 | 35 | 32 |
| 3 | 455,2 | 120,87 | 894,7 | 521,45 | 35 | 32 |

**Mjerenje:** BenchmarkDotNet 0.14.0 s `MemoryDiagnoser`, .NET 8, Release, 3 zagrijavanja i 10 iteracija, InMemory baza sa 100 i 1000 starijih zapisa.

- **Vrijeme:** pouzdano ubrzanje nije dokazano. Greške mjerenja su velike, a poredak se mijenja s količinom podataka.
- **Memorija:** verzija 3 alocira oko 1,6–2 KB manje (do približno 1%). Verzije 1 i 2 praktično su jednake originalu.
- **Razlog:** trošak upita i `DbContext`-a znatno nadmašuje mikro-optimizacije.
- **McCabe:** u verziji 1 pao je za 1 jer su `foreach` i `if` zamijenjeni jednim `||`. Verzija 1 zato više nema petlju; petlja je sačuvana u originalu.

![Benchmark](Screenshot%202026-12-25%20011436.png)

![Code Metrics nakon tuninga](Screenshot%202026-12-25%20011601.png)

## 5. Refaktoring

Nova metoda `SacuvajAktivnostiRefaktorisana` polazi od verzije 3.

| Stavka checkliste | Refaktoring | Promjena |
|---|---|---|
| Preduga metoda | Extract Method | zasebne metode za datum, dijete, spavanje, izvještaj i obroke |
| Duboka ugniježđenost | Introduce Guard Clause | rani povrati u `ObradiSpavanje` |
| Duplicirani kod | Remove Duplicate Code | jedna metoda `VratiNaEvidenciju` |

| Metrika (glavna metoda) | Poslije tuninga | Poslije refaktoringa |
|---|---:|---:|
| McCabe | 35 | 7 |
| Maintainability Index | 32 | 51 |
| Class Coupling | 31 | 24 |
| Linije izvornog koda | 157 | 46 |
| Izvršne linije | 60 | 19 |

Ponašanje je očuvano: svih 33 slučaja prolazi i na refaktorisanoj verziji.

Složenost je raspoređena na pomoćne metode; najveća je `ObradiSpavanje` (10). Zbir složenosti glavne i izdvojenih metoda (46) veći je od 35, jer svaka metoda ima osnovnu složenost 1. Poboljšane su čitljivost i održivost, a ne ukupan broj odluka.

Za refaktorisanu glavnu metodu: **N = 21, E = 26, V(G) = 7**.

![Code Metrics poslije refaktoringa](slike/metrike-refaktoring.png)

## 6. Zaključak

- Testovi potvrđuju isto ponašanje za sve verzije na ispitanim slučajevima.
- Primijenjene su tri tuning tehnike; dobitak u memoriji je mali, a ubrzanje nije dokazano.
- Refaktoring je donio najveće poboljšanje: McCabe 35 → 7 i MI 32 → 51 za glavnu metodu.
- **Ograničenja:** InMemory baza ne odražava stvarni SQL Server, mjerenja imaju velika odstupanja, a istovremeni unosi nisu testirani.

## 7. Dokazi i reference

- Commitovi: `939da45` (priprema), `da3e3aa` (testovi), `0818581`, `980c22c`, `b1a8e11` (tuning 1–3), `7b4058d` (benchmark), `29b6eb3` (refaktoring).
- Benchmark: `VVS.Projekat2.Zuhra.Benchmarks/` i `BenchmarkDotNet.Artifacts/results`.
- Pull Request: `projekat-2-Zuhra` → `projekat-2`.
