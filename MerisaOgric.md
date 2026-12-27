# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** [Merisa Ogrić]
* **Broj indeksa:** [19768]
* **Tim / Grupa:** [Grupa4-Tim2]
* **Analizirana metoda:** `DijeteController.UnosPodataka()` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira. 

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `[c19716]`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `[20]` | `[20]` | `[Identično]` |
| **Broj linija koda (LOC)** | - | `[72]` | - |
| **Indeks održavanja (MI)** | - | `[38]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[34]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  ![Kontrolni graf](dodatak_izvjestaju/MerisaOgric/01_kontrolnigraf.jpg)
* **Screenshot IDE Code Metrics alata:**
  ![Metrike originalne metode](dodatak_izvjestaju/MerisaOgric/01_metrike_original.jpg)
* **Raspisane putanje u kontrolom grafu:** Zbog petlji (čvorovi 37 i 41) broj svih putanja je neograničen, pa je izdvojen skup nezavisnih izvodljivih putanja koji pokriva sve grane grafa. V(G) = E − N + 2 = 64 − 46 + 2 = 20, ali je izvodljivo 18 nezavisnih putanja jer su neki uslovi međusobno zavisni (20 i 36, 24 i 40, 31 i 33).

| Putanja | Scenarij | Čvorovi |
|---|---|---|
| P1 | Korisnik nije prijavljen | 1-2-3 |
| P2 | Dijete nije pronađeno | 1-2-4-6-7-8 |
| P3 | Neispravan datum | 1-2-4-5-7-9-11-12-14-15-16-18-20-24-28-29-29a |
| P4 | Neispravno ime | 1-2-4-5-7-9-11-12-13-14-16-18-20-24-28-29-29a |
| P5 | Neispravni ime i datum | 1-2-4-5-7-9-11-12-13-14-15-16-18-20-24-28-29-29a |
| P6 | Ime je null | 1-2-4-5-7-9-10-11-12-13-14-16-18-20-24-28-29-29a |
| P7 | Duple bolesti | 1-2-4-5-7-9-11-12-14-16-18-20-24-25-26-27-28-29-29a |
| P8 | Preduga bolest | 1-2-4-5-7-9-11-12-14-16-18-19-20-24-25-26-28-29-29a |
| P9 | Duple alergije | 1-2-4-5-7-9-11-12-14-16-18-20-21-22-23-24-28-29-29a |
| P10 | Preduga alergija | 1-2-4-5-7-9-11-12-14-16-17-18-20-21-22-24-28-29-29a |
| P11 | Neispravan datum uz listu bolesti | 1-2-4-5-7-9-11-12-14-15-16-18-20-24-25-26-28-29-29a |
| P12 | Neispravan datum uz listu alergija | 1-2-4-5-7-9-11-12-14-15-16-18-20-21-22-24-28-29-29a |
| P13 | Ispravan unos bez lista i napomene | 1-2-4-5-7-9-11-12-14-16-18-20-24-28-30-31-33-34-35-36-39-40-43-44 |
| P14 | Ispravan unos s napomenom | 1-2-4-5-7-9-11-12-14-16-18-20-24-28-30-31-32-33-35-36-39-40-43-44 |
| P15 | Prazna lista bolesti | 1-2-4-5-7-9-11-12-14-16-18-20-24-25-26-28-30-31-33-34-35-36-39-40-41-43-44 |
| P16 | Prazna lista alergija | 1-2-4-5-7-9-11-12-14-16-18-20-21-22-24-28-30-31-33-34-35-36-37-39-40-43-44 |
| P17 | Jedna bolest | 1-2-4-5-7-9-11-12-14-16-18-20-24-25-26-28-30-31-33-34-35-36-39-40-41-42-41-43-44 |
| P18 | Jedna alergija | 1-2-4-5-7-9-11-12-14-16-18-20-21-22-24-28-30-31-33-34-35-36-37-38-37-39-40-43-44 |

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `[Ciklomatska kompleksnost 20 pokazuje da metoda ima mnogo grananja, pa je za njeno temeljito testiranje potreban veći broj testnih slučajeva. Indeks održavanja 38 i Class Coupling 34 ukazuju na to da metoda obavlja više odgovornosti i da je povezana s mnogo tipova. Zbog toga je dobar kandidat za refaktoring izdvajanjem manjih metoda.]`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[5155159]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)
 
| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Pokriveni su svi ostvarivi skupovi iskaza za autentifikaciju, vlasništvo nad djetetom, validaciju, uspješan upis i nevalidan povratak na View. | `UnosPodataka_ValidnoImeISviPodaci_SpremaPodatke`<br>`UnosPodataka_NevalidniPodaci_NeMijenjajuPostojeceZapise` |
| **Branch (Decision) coverage** | Da | Testirani su True i False ishodi odluka za korisnika, dijete, ime, datum, dužinu, duplikate i null/prazne liste. | `UnosPodataka_NijePrijavljen_VracaChallenge`<br>`UnosPodataka_TudjeDijete_VracaForbid`<br>`UnosPodataka_NeispravnoIme_VracaViewSaGreskom` |
| **Condition coverage** | Da | Pojedinačni uslovi granica datuma, broja riječi, dužine stavki i duplikata provjeravaju se True/False slučajevima. | `UnosPodataka_ImeOdJedneRijeci_VracaViewSaGreskom`<br>`UnosPodataka_DatumMladjiOdTriMjeseca_VracaViewSaGreskom`<br>`UnosPodataka_PredugackaAlergija_VracaViewSaGreskom` |
| **MCDC coverage** | Da | Nezavisni uslovi granice datuma i sastava imena/poređenja provjerani su zajedno s baznim validnim slučajevima. | `UnosPodataka_DatumMladjiOdTriMjeseca_VracaViewSaGreskom`<br>`UnosPodataka_DatumStarijiOdSedamGodina_VracaViewSaGreskom`<br>`UnosPodataka_NeispravnoIme_VracaViewSaGreskom` |
| **Loop coverage** | Da | Petlje za alergije i bolesti pokrivene su 0, 1 i više iteracija. | `UnosPodataka_PraznaListaAlergija_UklanjaPostojecuAlergiju`<br>`UnosPodataka_ViseAlergijaIBolesti_ZamjenjujeStareZapise` |
| **Data flow coverage** | Da | Pratimo definicije i upotrebu `ImePrezime`, `DatumRodjenja`, `Alergije`, `Bolesti` i `DodatnaNapomena`. | `UnosPodataka_RazmaciUImenuINapomeni_SpremaNormalizovaneVrijednosti`<br>`UnosPodataka_NevalidniPodaci_NeMijenjajuPostojeceZapise` |
| **Path coverage** | Ograničeno primjenjiva | Kombinacija svih validacija i petlji ima praktično velik broj kombinovanih putanja, pa su pokrivene reprezentativne ostvarive putanje. | `UnosPodataka_ValidnoImeISviPodaci_SpremaPodatke`<br>`UnosPodataka_ViseAlergijaIBolesti_ZamjenjujeStareZapise`<br>`UnosPodataka_NevalidniPodaci_NeMijenjajuPostojeceZapise` |
 

### 2.2. Dizajnirani testni slučajevi (Pregled)
 
| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `UnosPodataka_NijePrijavljen_VracaChallenge` | Neprijavljen korisnik; model djeteta ID 1 | `ChallengeResult`; baza se ne mijenja | 1 → 2 → 3 |
| **TC-02** | `UnosPodataka_TudjeDijete_VracaForbid` | Prijavljen roditelj 1; dijete pripada roditelju 2 | `ForbidResult`; baza se ne mijenja | 1 → 2 → 4 → 6 → 7 → 8 |
| **TC-03** | `UnosPodataka_ValidnoImeISviPodaci_SpremaPodatke` | Vrijedeće ime i datum; alergija; bolest | `RedirectToActionResult` i ispravni podaci u bazi | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 21 → 22 → 24 → 25 → 26 → 28 → 30 → 31 → 32 → 33 → 35 → 36 → 37 → 38 → 37 → 39 → 40 → 41 → 42 → 41 → 43 → 44 |
| **TC-04** | `UnosPodataka_NeispravnoIme_VracaViewSaGreskom` | Ime: `amar Hadžić` | `ViewResult`; ModelState greška za ime | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 13 → 14 → 16 → 18 → 20 → 24 → 28 → 29 → 29a |
| **TC-05** | `UnosPodataka_ImeOdJedneRijeci_VracaViewSaGreskom` | Ime: `Amar` | `ViewResult`; greška za nevalidan broj riječi | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 13 → 14 → 16 → 18 → 20 → 24 → 28 → 29 → 29a |
| **TC-06** | `UnosPodataka_PraznoIme_VracaViewSaGreskom` | Ime sastavljeno od razmaka | `ViewResult`; greška za obavezno ime | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 13 → 14 → 16 → 18 → 20 → 24 → 28 → 29 → 29a |
| **TC-07** | `UnosPodataka_DatumMladjiOdTriMjeseca_VracaViewSaGreskom` | Datum rođenja starosti 2 mjeseca | `ViewResult`; greška za datum | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 15 → 16 → 18 → 20 → 24 → 28 → 29 → 29a |
| **TC-08** | `UnosPodataka_DatumStarijiOdSedamGodina_VracaViewSaGreskom` | Datum stariji od 7 godina za jedan dan | `ViewResult`; greška za datum | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 15 → 16 → 18 → 20 → 24 → 28 → 29 → 29a |
| **TC-09** | `UnosPodataka_DatumTacnoTriMjeseca_SpremaPodatke` | Datum tačno 3 mjeseca starosti | `RedirectToActionResult`; datum se upisuje | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 24 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 39 → 40 → 43 → 44 |
| **TC-10** | `UnosPodataka_DatumTacnoSedamGodina_SpremaPodatke` | Datum tačno 7 godina starosti | `RedirectToActionResult`; datum se upisuje | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 24 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 39 → 40 → 43 → 44 |
| **TC-11** | `UnosPodataka_PredugackaAlergija_VracaViewSaGreskom` | Jedna alergija dužine 101 znak | `ViewResult`; greška za dužinu alergije | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 17 → 18 → 20 → 21 → 22 → 24 → 28 → 29 → 29a |
| **TC-12** | `UnosPodataka_PredugackaBolest_VracaViewSaGreskom` | Jedna bolest dužine 101 znak | `ViewResult`; greška za dužinu bolesti | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 19 → 20 → 24 → 25 → 26 → 28 → 29 → 29a |
| **TC-13** | `UnosPodataka_AlergijaTacnoStoZnakova_SpremaPodatke` | Alergija dužine tačno 100 znakova | `RedirectToActionResult`; alergija se upisuje | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 21 → 22 → 24 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 37 → 38 → 37 → 39 → 40 → 43 → 44 |
| **TC-14** | `UnosPodataka_DuplikatAlergije_VracaViewSaGreskom` | `Mlijeko` i ` mlijeko ` | `ViewResult`; greška za duplikat alergije | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 21 → 22 → 23 → 24 → 28 → 29 → 29a |
| **TC-15** | `UnosPodataka_DuplikatBolesti_VracaViewSaGreskom` | `Astma` i `ASTMA` | `ViewResult`; greška za duplikat bolesti | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 24 → 25 → 26 → 27 → 28 → 29 → 29a |
| **TC-16** | `UnosPodataka_PraznaListaAlergija_UklanjaPostojecuAlergiju` | Prazne liste alergija i bolesti | `RedirectToActionResult`; postojeće stavke se uklanjaju | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 21 → 22 → 24 → 25 → 26 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 37 → 39 → 40 → 41 → 43 → 44 |
| **TC-17** | `UnosPodataka_NullListeAlergijaIBolesti_UklanjaPostojeceZapise` | `Alergije = null`, `Bolesti = null` | `RedirectToActionResult`; postojeće stavke se uklanjaju | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 24 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 39 → 40 → 43 → 44 |
| **TC-18** | `UnosPodataka_NullNapomenaIListe_SpremaPrazneVrijednosti` | Null alergije, bolesti i napomena | `RedirectToActionResult`; prazna napomena i bez zdravstvenih stavki | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 24 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 39 → 40 → 43 → 44 |
| **TC-19** | `UnosPodataka_ViseAlergijaIBolesti_ZamjenjujeStareZapise` | Tri alergije sa praznom stavkom i dvije bolesti | `RedirectToActionResult`; stare stavke se zamjenjuju novim | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 21 → 22 → 24 → 25 → 26 → 28 → 30 → 31 → 33 → 34 → 35 → 36 → 37 → 38 → 37 → 38 → 37 → 39 → 40 → 41 → 42 → 41 → 42 → 41 → 43 → 44 |
| **TC-20** | `UnosPodataka_RazmaciUImenuINapomeni_SpremaNormalizovaneVrijednosti` | Višestruki razmaci u imenu i napomeni | Ime i napomena se normalizuju i upisuju | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 14 → 16 → 18 → 20 → 24 → 28 → 30 → 31 → 32 → 33 → 35 → 36 → 39 → 40 → 43 → 44 |
| **TC-21** | `UnosPodataka_NevalidniPodaci_NeMijenjajuPostojeceZapise` | Nevalidno ime, datum i alergija dužine 101 znak | `ViewResult`; postojeći podaci ostaju neizmijenjeni | 1 → 2 → 4 → 5 → 7 → 9 → 11 → 12 → 13 → 14 → 15 → 16 → 17 → 18 → 20 → 21 → 22 → 24 → 28 → 29 → 29a 

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**

![Test Explorer](dodatak_izvjestaju/MerisaOgric/02_testovi_whitebox.png)

![Code Coverage](dodatak_izvjestaju/MerisaOgric/03_code_coverage.png)

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `[BenchmarkDotNet - 95 mjerenih iteracija]`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `5155159` | Početno stanje metode | 99,15 µs | 89,08 KB | 20 | 38 |
| **1. Spajanje petlji** | `0f4cc6d` | Provjera dužine, duplikata i čišćenje alergija i bolesti obavljaju se u jednom prolazu kroz svaku listu. | 110,74 µs | 88,52 KB | 26 | 35 |
| **2. Postavljanje kapaciteta kolekcija** | `5821af2` | Liste i skupovi dobijaju početni kapacitet prema broju ulaznih stavki. | 110,87 µs | 88,30 KB | 34 | 34 |
| **3. Zamjena regularnog izraza ručnom obradom** | `eebdaa7` | Sređivanje razmaka u imenu pomoću `Regex.Replace` zamijenjeno je metodom `NormalizujIme`. | 104,78 µs | 88,29 KB | 33 | 34 |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[eebdaa7]`
 **Kratka analiza (maksimalno 4 rečenice):** `[Tuning nije ubrzao metodu: verzije 1, 2 i 3 sporije su od originala, dok je alocirana memorija manja, ali ne znatno. Vjerovatno obrada kratkih listi čini mali dio ukupnog posla u odnosu na rad s bazom, pa dodatne kolekcije i provjere nisu donijele dobitak. McCabe je porastao s 20 na 33 zbog dodatnih uslova.  Indeks održavanja pao je s 38 na 34 jer je glavna metoda postala duža i složenija]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[1b11358]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Replace a magic number with a named constant | Code is duplicated | Ponovljeni broj 100 zamijenjen je imenovanom konstantom. |
| **2.** | Extract a routine | Code is duplicated | Obrada alergija i bolesti izdvojena je u jednu parametrizovanu metodu `ObradiStavkeRefaktor2`. |
| **3.** | Extract a routine | A routine is too long | Validacija imena i datuma rođenja izdvojena je u zasebnu metodu. |
| **4.** | Extract a routine | A routine is too long | Ažuriranje djeteta i spremanje u bazu izdvojeno je u `SnimiPodatkeRefaktor4`. |
| **5.** | Extract a routine | A routine is too long | Dodavanje grešaka za dužinu i duplikate stavki izdvojeno je u zasebnu metodu. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 33 | 5 | -28 |
| **Broj linija koda (LOC)** | 96 | 34 | -62 |
| **Indeks održavanja (MI)** | 34 | 51 | +17 |

 **Screenshot finalnog stanja Code Metrics alata:**
  ![CodeMetrica konacno](dodatak_izvjestaju/MerisaOgric/12_metrics_final.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Refaktoringom je McCabe glavne metode smanjen s 33 na 5, što je pozitivan efekat, broj linija s 96 na 34, a indeks održavanja povećan s 34 na 51. Najveći pomak donijelo je uklanjanje dupliranog koda za alergije i bolesti, a daljim izdvajanjem metoda glavna metoda postala je preglednija. Dio složenosti premješten je u manje pomoćne metode, dok je Class Coupling smanjen s 31 na 29.]`
