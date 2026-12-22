# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

- **Ime i prezime studenta:** Belma Planinčić
- **Broj indeksa:** 19716
- **Tim / Grupa:** Grupa 4 / Tim 2
- **Analizirana metoda:** `SazetakAktivnostiController.OdgajateljPregled()`

> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica – duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira.

Metodu nisam morala proširivati jer je njena početna ciklomatska kompleksnost veća od 7 (ručno 19, prema Code Metrics alatu 20).

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `a3118182a2d2133995c9a365b582a33ff133913a`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
|---|---:|---:|---|
| Ciklomatska kompleksnost ($V(G)$) | 19 | 20 | Razlika 1; moguće različito računanje operatora `?.` i `??`, nije potvrđeno. |
| Broj linija koda (LOC) | - | 178 | Lines of Source Code; izvršivih 82. |
| Indeks održavanja (MI) | - | 29 | - |
| Dubina nasljeđivanja / Coupling | - | 35 | Class Coupling; dubina nasljeđivanja na nivou metode nije primjenjiva. |

### 1.2. Kontrolni graf i IDE Code Metrics

- **Rukom nacrtan kontrolni graf (CFG):** Kontrolni tok sam analizirala i graf nacrtala rukom; posebno sam nacrtala i tri manja grafa za složene LINQ predikate.

![Glavni kontrolni graf: 38 čvorova, 48 grana](dodatak_izvjestaju/BelmaPlanincic/slike/01_CFG_OdgajateljPregled_rucno.jpg)

![Izdvojeni logički grafovi LINQ predikata A, B i C](dodatak_izvjestaju/BelmaPlanincic/slike/02_CFG_LINQ_predikati_ABC_rucno.jpg)

Za glavni graf dobila sam $V(G)=E-N+2p=48-38+2=12$ (11 odluka i jedan ulaz/izlaz). U proširenom ručnom proračunu iz koda dobila sam $1+6+1+3+1+7=19$: šest `if` odluka, jedan `foreach`, tri ternarna operatora, jedan nullable izraz i sedam operatora `&&`. Grafovi A, B i C imaju zasebno kompleksnost 4, 4 i 5; oni predstavljaju logičku dekompoziciju LINQ upita, a ne dodatne return putanje glavne metode. Značenje svakog čvora, linije koda i izlazne grane navela sam u tabelama 1.1–2.3 u [bilješkama uz izvještaj](dodatak_izvjestaju/BelmaPlanincic/Biljeske_izvjestaj.docx).

- **Screenshot IDE Code Metrics alata:**

![Početne metrike: MI 29, CC 20, Coupling 35, LOC 178](dodatak_izvjestaju/BelmaPlanincic/slike/03_CodeMetrics_V0.webp)

- **Raspisane putanje u kontrolnom grafu:** 

| Put | Test ili red | Slijed čvorova |
|---|---|---|
| P01 | TC-01 (SC01) | 1-2-3-38 |
| P02 | TC-02 (SC02) | 1-2-4-5-6-7-8-9-11-12-14-15-17-18-19-38 |
| P03 | TC-03 (SC03) | 1-2-4-5-7-8-10-11-13-14-16-17-18-20-21-22-38 |
| P04 | TC-04 (SC04) | 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-27-29-30-32-33-34-36-24-37-38 |
| P05 | TC-05 (SC05) | 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-28-29-31-32-33-35-36-24-37-38 |
| P06 | TC-51 (P06) | 1-2-4-5-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-27-29-30-32-33-34-36-24-37-38 |
| P07 | TC-52 (P07) | 1-2-4-5-6-7-8-9-11-12-14-15-17-18-20-21-23-24-25-26-27-29-30-32-33-34-36-24-37-38 |
| P08 | TC-53 (P08) | 1-2-4-5-6-7-8-10-11-13-14-16-17-18-20-21-23-24-25-26-27-29-30-32-33-34-36-24-37-38 |
| P09 | TC-46 (D0R1A1) | 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-28-29-30-32-33-34-36-24-37-38 |
| P10 | TC-48 (D1R0A1) | 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-27-29-31-32-33-34-36-24-37-38 |
| P11 | TC-54 (2 djece) | 1-2-4-5-6-7-8-10-11-12-14-16-17-18-20-21-23-24-25-26-27-29-30-32-33-34-36-24-25-26-27-29-30-32-33-34-36-24-37-38 |

Zbog petlje broj svih mogućih izvršivih putanja nije konačan. Za prijavljenog korisnika putanja može završiti u čvoru 19 (bez generisanja), 22 (bez djece) ili proći najmanje jednom kroz tijelo petlje; tijelo je oblika 24 → 25 → 26 → (27 ili 28) → 29 → (30 ili 31) → 32 → 33 → (34 ili 35) → 36 → 24, a nakon zadnjeg djeteta slijedi 24 → 37 → 38. Odluke o periodu u čvorovima 8 i 14 nisu nezavisne, pa sam izdvojila 11 linearno nezavisnih ostvarivih baznih putanja (rang 11), koje zajedno obuhvataju svih 48 grana; P04 i P05 su dopunjene sa svih osam kombinacija doručka, ručka i dolaska kroz parametrizirane testove. Detaljna matrica grananja, putanja i toka podataka nalazi se u poglavlju 3 [bilješki uz izvještaj](dodatak_izvjestaju/BelmaPlanincic/Biljeske_izvjestaj.docx).

Pri tome se u pripremi perioda mogu kombinovati dvije grane odabira grupe (5), dvije grane početnog datuma (11) i dvije usklađene grane perioda (8 i 14). Tako su sve porodice putanja opisane, a reprezentativni putevi konkretno raspisani u tabeli.

Putanje izdvojenih LINQ predikata raspisala sam prema oznakama na drugom ručnom crtežu:

| Predikat | Putanje (slijed čvorova) |
|---|---|
| A – djeca | A1–A2–A6–A7; A1–A2–A3–A6–A7; A1–A2–A3–A4–A6–A7; A1–A2–A3–A4–A5–A7 |
| B – dnevni izvještaji | B1–B2–B6–B7; B1–B2–B3–B6–B7; B1–B2–B3–B4–B6–B7; B1–B2–B3–B4–B5–B7 |
| C – evidencije | C1–C2–C7–C8; C1–C2–C3–C7–C8; C1–C2–C3–C4–C7–C8; C1–C2–C3–C4–C5–C7–C8; C1–C2–C3–C4–C5–C6–C8 |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Početni MI od 29 i 178 linija koda pokazuju da metoda ima mnogo odgovornosti na jednom mjestu, od učitavanja podataka do izračunavanja sažetaka. Ciklomatska kompleksnost 20 upućuje na veliki broj odluka koje treba sistematično testirati, naročito kod filtriranja, odabira perioda i obrade djece. Zbog toga sam prije optimizacije pripremila white-box testove kako bih mogla provjeriti da izmjene nisu narušile postojeće ponašanje.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `ead1307`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

Testove sam implementirala u projektu `VVS.Projekat2.Tests`, klasi `OdgajateljPregledWhiteBoxTests` (MSTest, .NET 8, Moq i EF Core InMemory). Svaki slučaj koristi zaseban kontekst i simuliranog korisnika; testiram izlaz kontrolera, ne middleware ili stvarnu SQL bazu.

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
|---|:---:|---|---|
| Statement coverage | Da | 100% linija i blokova glavne metode u Visual Studio Code Coverage; linijski/blokovski obuhvat koristila sam kao pokazatelj obuhvata naredbi. | `OdgajateljPregled_KorisnikNijePrijavljen`, `OdgajateljPregled_MjesecBezGenerisanja`, `OdgajateljPregled_GenerisanjeBezDjece`, `OdgajateljPregled_IspravanProracunSazetka`, `OdgajateljPregled_BezObrokaIDolazaka` |
| Branch (Decision) coverage | Da | Ručno mapirano 22/22 ishoda 11 odluka glavnog CFG-a (100% u tom obuhvatu); nije zasebno očitanje IDE metrike. | Istih pet metoda, `Putanje_KombinacijeOdluka`, `DataFlow_NormalizacijaPerioda` |
| Condition coverage | Da | Obuhvat ostvarivih T/F ishoda pojedinačnih uslova i kombinacija u A, B, C; ne tvrdim da je SQL evaluacija instrumentirana. | `OdgajateljPregled_FiltriranjeDjece`, `PredikatA_KombinacijeDjece`, `PredikatB_KombinacijeIzvjestaja`, `PredikatC_KombinacijeEvidencija` |
| MCDC coverage | Da | Dizajnirala sam MC/DC parove za predikate A, B i C; kod null grupe i naknadnog filtriranja po ID-u postoji maskiranje, pa strogi unique-cause MC/DC nije u cijelosti dokaziv ovim izlaznim testovima. | `PredikatA_KombinacijeDjece`, `PredikatB_KombinacijeIzvjestaja`, `PredikatC_KombinacijeEvidencija` |
| Loop coverage | Da | Nula djece (raniji return), jedno, dvoje i pet djece; metoda nema definisan maksimalan broj iteracija. | `OdgajateljPregled_GenerisanjeBezDjece`, `OdgajateljPregled_IspravanProracunSazetka`, `Petlja_ObradaViseDjece` |
| Data flow coverage | Da | Reprezentativne definicije i upotrebe perioda, ID-eva, izvještaja, dolazaka, obroka, spavanja i napomena; ne tvrdim potpun all-DU-paths obuhvat. | `DataFlow_VikendNeUlaziUSazetak`, `DataFlow_OdvojeniPodaciDjeceICjelobrojnoDijeljenje`, `DataFlow_NormalizacijaPerioda`, `OdgajateljPregled_IspravanProracunSazetka` |
| Path coverage | Da | Bazne ostvarive putanje i kombinacije odluka; potpuni obuhvat svih putanja nije primjenjiv zbog neograničenog broja iteracija. | Pet osnovnih testova iz Statement coverage, `Putanje_KombinacijeOdluka`, `Petlja_ObradaViseDjece` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
|---|---|---|---|---|
| TC-01 | `OdgajateljPregled_KorisnikNijePrijavljen` | Korisnik null; podrazumijevani parametri | Preusmjeravanje na /Account/Login | P01: 1 → 2 → 3 → 38 |
| TC-02 | `OdgajateljPregled_MjesecBezGenerisanja` | Mjesec, 17.11.2026. u 12 h, grupa 1, generisi=false | Period 1–30.11., grupa 1, bez sažetaka | P02; 5-T, 8-T, 11-T, 14-T, 18-T |
| TC-03 | `OdgajateljPregled_GenerisanjeBezDjece` | Sedmica, pocetak=null, grupaId=null, generisi=true, 0 djece | Ponedjeljak–petak, prazna lista sažetaka | P03; 5-F, 8-F, 11-F, 14-F, 18-F, 21-T |
| TC-04 | `OdgajateljPregled_IspravanProracunSazetka` | Sedmica, 16.11.2026., grupa 1, generisi=true; 1 dijete, 2 izvještaja, 2 dolaska, 1 odlazak | 4 obroka, prosjeci 2 i 2,5; 180 min ukupno i 90 min prosječno spavanje, 1 napomena | P04; 21-F, 24-T/F, 26-T, 29-T, 33-T |
| TC-05 | `OdgajateljPregled_BezObrokaIDolazaka` | Isti period i grupa; 1 dijete, izvještaj od 60 min, bez obroka i evidencija | 0 obroka/dolazaka/odlazaka, oba prosjeka obroka null, prosjek spavanja 0 | P05; 26-F, 29-F, 33-F |
| TC-06 | `OdgajateljPregled_FiltriranjeDjece` | Aktivno vlastito, neaktivno, bez grupe, aktivno tuđe dijete; grupa null, generisi=false | U model ulazi samo aktivno dijete vlastite grupe | Čvor 4, predikat A (A2–A4), 18-T |
| TC-07–12 | `PredikatA_KombinacijeDjece` | Aktivno true/false × grupa null/vlastita/tuđa | Uključeno samo aktivno vlastito dijete | 4, A2–A4; 5-F, 18-T |
| TC-13–22 | `PredikatB_KombinacijeIzvjestaja` | Pripada true/false × pomak -3, 0, 2, 4, 7 dana od 16.11. | Izvještaj ulazi u sažetak samo za vlastito dijete unutar perioda; ostali daju 0 | 23, B2–B4; 26, 29 |
| TC-23–42 | `PredikatC_KombinacijeEvidencija` | Pripada true/false × evidentirano true/false × istih 5 datumskih pomaka | Broj dolazaka i odlazaka po 1 samo za pripadajuću evidentiranu evidenciju u periodu, inače 0 | 23, C2–C5; 33-T/F |
| TC-43–53 | `Putanje_KombinacijeOdluka` | 8 kombinacija prisustva doručka, ručka i dolaska; dodatno P06 bez grupe, P07 mjesec, P08 bez početnog datuma | Ispravni prosjeci ili null, broj obroka i dolazaka, prosjek spavanja 60 ili 0, odgovarajući period | P04/P05, P06–P10; 26, 29, 33 u svih 8 kombinacija |
| TC-54–55 | `Petlja_ObradaViseDjece` | 2 i 5 djece, 1 izvještaj/dolazak po djetetu | Tačan broj sažetaka, podaci odvojeni za svako dijete | P11 za dvoje, analogno pet prolaza; 24 → 25 … 36 → 24 |
| TC-56 | `DataFlow_VikendNeUlaziUSazetak` | Mjesec; zapisi petak, subota, nedjelja | Samo petak: 1 dolazak, 2 obroka, 60 min, napomena Petak | 23, filter radnog dana; 14-T, 33-T |
| TC-57 | `DataFlow_OdvojeniPodaciDjeceICjelobrojnoDijeljenje` | 2 djece; različiti zapisi; 181 min i 2 dolaska za prvo dijete | 181/2 = 90; sortirane napomene; drugo dijete ima 25 min i prosjek 0 | 24–36 dvaput; 26-T/F, 29-T, 33-T/F |
| TC-58–59 | `DataFlow_NormalizacijaPerioda` | mJeSeC / Nepoznat, 17.11.2026. u 13 h, grupa null, generisi=false | Mjesec 1–30.11. / Sedmica 16–20.11.; prazan sažetak | 8-T/F, 11-T, 14-T/F, 18-T |

Ukupno 14 testnih metoda, odnosno 59 pojedinačnih slučajeva (parametrizirani redovi računaju se zasebno). Svih 59 slučajeva pojedinačno sam navela u poglavlju 4, a detaljnu testnu matricu u poglavlju 3 [bilješki uz izvještaj](dodatak_izvjestaju/BelmaPlanincic/Biljeske_izvjestaj.docx).

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**

![567/567 uspješnih testova: 508 postojećih i 59 novih](dodatak_izvjestaju/BelmaPlanincic/slike/04_TestExplorer_V0_567_proslo.webp)

![100% Block Coverage i 100% Line Coverage metode OdgajateljPregled](dodatak_izvjestaju/BelmaPlanincic/slike/05_CodeCoverage_V0_metoda_100posto.webp)

![Detaljni Code Coverage originalne metode i LINQ predikata](dodatak_izvjestaju/BelmaPlanincic/slike/07_CodeCoverage_V0_detaljno.webp)

Pored 59/59 uspješnih novih testova, prošlo je svih 508 prethodnih testova, bez neuspješnih ili preskočenih. U početnoj analizi ukupno je bilo pokriveno 5,9% blokova i 5,1% linija instrumentiranog koda, jer sam pokretala samo testove odabrane metode; sama metoda već je imala 100% linija i blokova, a dodatni testovi proširili su obuhvat uslova, putanja i toka podataka. [Početni ukupni Code Coverage](dodatak_izvjestaju/BelmaPlanincic/slike/08_CodeCoverage_pocetni_ukupni.webp) i [pokrivenost LINQ predikata](dodatak_izvjestaju/BelmaPlanincic/slike/06_CodeCoverage_V0_LINQ.webp).

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** BenchmarkDotNet 0.14.0, Release, .NET 8.0.34, MemoryDiagnoser, 1 launch, 3 warmup i 10 iteracija; EF Core InMemory, sintetički podaci za 50 i 200 djece (20 izvještaja i 40 evidencija po djetetu), generisani izvan mjerenja u GlobalSetup. Mjerenje uključuje poziv metode i zajednički trošak kreiranja/otpuštanja DbContext-a po operaciji.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja (μs / ms) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
|---|---|---|---|---|---:|---:|
| 0. Baseline (prije tuninga) | `a311818` | Početno stanje metode | 50: 7,110 ms; 200: 37,623 ms | 50: ≈5 458 KB; 200: ≈21 023 KB | 20 | 29 |
| 1. Minimiziranje rada u petlji (ToLookup) | `ead1307` | Izvještaje i evidencije grupisala sam po ID-u djeteta prije petlje umjesto ponovnog filtriranja za svako dijete. | 50: 7,335 ms; 200: 28,806 ms | 50: ≈5 489 KB; 200: ≈21 125 KB | 20 | 29 |
| 2. Loop Jamming | `ead1307` | Spojila sam višestruke prolaze za agregacije u jednu petlju kroz evidencije i jednu kroz izvještaje pojedinog djeteta. | 50: 6,799 ms; 200: 28,039 ms | 50: ≈5 417 KB; 200: ≈20 859 KB | 27 | 28 |
| 3. Isključivanje praćenja entiteta (AsNoTracking) | `ead1307` | U četiri upita koja služe samo za čitanje dodala sam `AsNoTracking()` kako bih smanjila trošak EF Core change trackinga. | 50: 2,137 ms; 200: 8,176 ms | 50: ≈2 836 KB; 200: ≈11 039 KB | 27 | 28 |

Vrijednosti su iz posljednjeg zajedničkog mjerenja sve četiri verzije, kako bi uslovi poređenja bili jednaki; memorija je približno preračunata iz prikazanih MB (1 MB = 1024 KB) zbog zaokruživanja u izvornom ispisu. V0–V3 su ostale odvojene metode. White-box testove, V1–V3 i njihove testove commitovala sam zajedno (`ead1307`), zbog čega se isti hash ponavlja u tabeli.

![Početno mjerenje originalne metode](dodatak_izvjestaju/BelmaPlanincic/slike/09_Benchmark_V0.png)

![Zajedničko mjerenje V0 i V1](dodatak_izvjestaju/BelmaPlanincic/slike/10_Benchmark_V0_V1.png)

[Code Metrics V0 i V1](dodatak_izvjestaju/BelmaPlanincic/slike/11_CodeMetrics_V0_V1.webp) i [regresijska provjera nakon V1: 626/626](dodatak_izvjestaju/BelmaPlanincic/slike/12_TestExplorer_V0_V1_626_proslo.webp).

![Zajedničko mjerenje V0, V1 i V2](dodatak_izvjestaju/BelmaPlanincic/slike/13_Benchmark_V0_V1_V2.png)

![Završno zajedničko mjerenje V0–V3](dodatak_izvjestaju/BelmaPlanincic/slike/14_Benchmark_V0_V1_V2_V3.png)

![Code Metrics nakon treće faze optimizacije](dodatak_izvjestaju/BelmaPlanincic/slike/15_CodeMetrics_V0_V1_V2_V3.webp)

![Regresijska provjera V0–V3: 744/744 uspješnih testova](dodatak_izvjestaju/BelmaPlanincic/slike/16_TestExplorer_V0_V1_V2_V3_744_proslo.webp)

Detaljne rezultate svih mjerenja, uključujući varijabilnost, memoriju i metrike, navela sam u poglavlju 5 [bilješki uz izvještaj](dodatak_izvjestaju/BelmaPlanincic/Biljeske_izvjestaj.docx).

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `ead1307`

**Kratka analiza (maksimalno 4 rečenice):** U završnom mjerenju V1 nije ubrzala obradu 50 djece, ali je za 200 djece bila brža od originala, dok je V2 uz manje alokacije uvela eksplicitne petlje i uslove, zbog čega je CC porastao sa 20 na 27, a MI pao sa 29 na 28. Najveće poboljšanje postigla sam u V3: u odnosu na V0 vrijeme je smanjeno za 69,94% i 78,27%, a alocirana memorija za 48,03% i 47,49% za 50 odnosno 200 djece. CC i MI ostali su isti kao u V2 jer `AsNoTracking()` nije uveo nove odluke, a nakon optimizacije uspješno sam izvršila svih 744 testa. Rezultati važe za korišteni InMemory benchmark sa sintetičkim podacima, uz varijabilnost mjerenja, i ne predstavljaju direktno mjerenje produkcijske SQL baze.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `307f000` (kod refaktoringa: `ff77381`; regresijski testovi: `307f000`).

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
|---:|---|---|---|
| 1. | Extract Method | Structure – prekomjerno kompleksne cjeline koje treba podijeliti | Izdvojila sam učitavanje i filtriranje djece u `UcitajDjecuZaPregledR`. |
| 2. | Extract Method | Structure – dobro strukturiran kod | Izdvojila sam normalizaciju perioda, kalendarske granice i kreiranje modela u `KreirajModelPregledaR`. |
| 3. | Extract Method | Structure – prekomjerno kompleksne cjeline koje treba podijeliti | Upite za dnevne izvještaje i evidencije razdvojila sam u `UcitajIzvjestajeZaPregledR` i `UcitajEvidencijeZaPregledR`. |
| 4. | Extract Method | Structure – dobro strukturiran, dosljedno organizovan kod | Kreiranje sažetka za jedno dijete izdvojila sam u `KreirajSazetakDjetetaR`, koji delegira pojedinačne proračune. |
| 5. | Extract Method | Loops and Branches – potpune, pravilno strukturirane petlje i grananja | Izdvojila sam brojanje evidencija u `PrebrojEvidencijeR` i obradu izvještaja u `ObradiIzvjestajeR`, zadržavajući Loop Jamming. |
| 6. | Extract Method | Arithmetic Operations – provjera nazivnika na nulu | Proračun prosječnog spavanja izdvojila sam u `IzracunajProsjecnoSpavanjeR`, uz postojeću zaštitu dijeljenja nulom. |

U svim koracima primijenila sam Extract Method na različite odgovornosti; optimizacije iz V3 i postojeća poslovna pravila sam zadržala. [Korištena checklista](dodatak_izvjestaju/BelmaPlanincic/slike/17_Checklista_za_inspekciju_koda.webp).

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena (Δ) |
|---|---:|---:|---:|
| Ciklomatska kompleksnost ($V(G)$) | 27 | 5 | −22 |
| Broj linija koda (LOC) | 195 | 50 | −145 |
| Indeks održavanja (MI) | 28 | 46 | +18 |

**Screenshot finalnog stanja Code Metrics alata:**

![Code Metrics refaktorisane metode i pomoćnih metoda](dodatak_izvjestaju/BelmaPlanincic/slike/18_CodeMetrics_refaktorisana_i_pomocne_metode.webp)

![Završno regresijsko testiranje: 803/803 uspješnih](dodatak_izvjestaju/BelmaPlanincic/slike/19_TestExplorer_zavrsno_803_proslo.webp)

![Prošireni prikaz testova svih pet verzija](dodatak_izvjestaju/BelmaPlanincic/slike/20_TestExplorer_zavrsno_803_po_klasama.webp)

Metrike se odnose na glavnu metodu; dodatno, Class Coupling je smanjen sa 36 na 29, a izvršive linije sa 84 na 28. Pregled svih izdvojenih metoda i regresijskih testova navela sam u poglavlju 6 [bilješki uz izvještaj](dodatak_izvjestaju/BelmaPlanincic/Biljeske_izvjestaj.docx). [Git log sa završnim commitovima](dodatak_izvjestaju/BelmaPlanincic/slike/21_Git_log_zavrsni.png).

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Nakon što sam izdvojila osam pomoćnih metoda, glavna metoda sa 50 linija jasnije prikazuje redoslijed obrade, CC joj je smanjen sa 27 na 5 (81,48%), a MI povećan sa 28 na 46. Kompleksnost nije nestala već je raspoređena u manje cjeline, pri čemu nijedna nova pomoćna metoda nema CC veći od 7. Svih 803 testa uspješno sam izvršila (59 po svakoj od pet verzija i 508 postojećih), što potvrđuje očuvanje očekivanog ponašanja u testiranim scenarijima; performanse sam mjerila do V3, a refaktoring sam vrednovala metrikama i regresijskim testovima.
