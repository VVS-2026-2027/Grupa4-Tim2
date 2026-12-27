# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Zuhra Ramčilović
* **Broj indeksa:** 19613
* **Tim / Grupa:** Grupa4-Tim2
* **Analizirana metoda:** `DnevniIzvjestajController.SacuvajAktivnosti()`


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Proširenje kompleksnosti nije bilo potrebno, jer je $V(G)$ veći od 7. Metoda nije imala eksplicitnu petlju, pa je `.Any` u lokalnoj funkciji `ImaUnosVremena` zamijenjen ekvivalentnim `foreach`; ponašanje je isto i svih 508 postojećih testova je prošlo.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `939da45`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 13 (N=34, E=45) | 36 | IDE broji i lokalne funkcije, lambde i operatore `\|\|`, `&&`, `??` |
| **Broj linija koda (LOC)** | - | 169 (izvršnih 66) | - |
| **Indeks održavanja (MI)** | - | 31 | - |
| **Dubina nasljeđivanja / Coupling** | - | 3 (klasa) / 34 (metoda) | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**

  ![CFG](dodatak_izvjestaju/ZuhraRamcilovic/cfg.jpg)

* **Screenshot IDE Code Metrics alata** (red `SacuvajAktivnosti` je početno stanje):

  ![Code Metrics](dodatak_izvjestaju/ZuhraRamcilovic/metrike-tuning.png)

* **Raspisane putanje u kontrolnom grafu:**

Čvorovi: P1 korisnik je null, P2 odgajatelj je null, P3 datum neispravan, P4 dijete je null, P5 unos nije dozvoljen, P6 uneseno spavanje, P7 nepotpun unos, P8 neispravan format, P9 van 08–16, P10 kraj ≤ početak, P11 izvještaj ne postoji, P12 oba vremena postoje, K kraj. **A** označava zajednički početak `P1(F) → P2(F) → P3(F) → P4(F) → P5(F)`.

1. `P1(T) → K`
2. `P1(F) → P2(T) → K`
3. `P1(F) → P2(F) → P3(F) → P4(T) → K`
4. `P1(F) → P2(F) → P3(F) → P4(F) → P5(T) → K`
5. `A → P6(F) → P11(T) → P12(F) → K`
6. `A → P6(T) → P7(T) → K`
7. `A → P6(T) → P7(F) → P8(T) → K`
8. `A → P6(T) → P7(F) → P8(F) → P9(T) → K`
9. `A → P6(T) → P7(F) → P8(F) → P9(F) → P10(T) → K`
10. `A → P6(T) → P7(F) → P8(F) → P9(F) → P10(F) → P11(T) → P12(T) → K`
11. `P1(F) → P2(F) → P3(T) → P4(F) → P5(F) → P6(F) → P11(T) → P12(F) → K`
12. `A → P6(F) → P11(F) → P12(F) → K`

Ovo su ostvarive bazne putanje: ima ih 12, a ne 13, jer P12 zavisi od P6. P3 i P11 mogu se kombinovati i s ostalim granama, ali te kombinacije nisu nove nezavisne putanje.

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza:** Visoka složenost (36) i nizak MI (31) pokazuju da je metoda teška za održavanje. Za testiranje treba mnogo slučajeva jer jedna metoda radi provjere pristupa, validaciju vremena i snimanje podataka.

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `da3e3aa`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

Nazivi metoda za oznake TC nalaze se u tabeli 2.2.

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | / | TC-01 do TC-15 |
| **Branch (Decision) coverage** | Da | / | TC-01 do TC-15 |
| **Condition coverage** | Da | Uslovi metode i lokalnih funkcija; predikati u upitima nisu svi ispitani | TC-07 do TC-10, TC-14, TC-15 |
| **MCDC coverage** | Da | Za P6, P7, P9 i uslove u `TryParseVrijeme`; kod P12 nije moguće jer oba uslova uvijek imaju istu vrijednost | TC-07 do TC-10 |
| **Loop coverage** | Da | Petlja uvijek ima 2 elementa, pa 0 iteracija nije moguće | TC-07, TC-08, TC-12 |
| **Data flow coverage** | Da | / | TC-06, TC-12, TC-13 |
| **Path coverage** | Da | Pokrivene su bazne putanje, ne sve kombinacije grana | TC-01 do TC-13 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `BezKorisnika_VracaUnauthorized` | nema korisnika | Unauthorized | putanja 1 |
| **TC-02** | `NijeOdgajatelj_VracaForbid` | korisnik nije odgajatelj | Forbid | putanja 2 |
| **TC-03** | `DijeteNijeUGrupi_VracaNotFound` | dijete ne postoji u grupi | NotFound | putanja 3 |
| **TC-04** | `BezDolaska_OdbijaUnos` | nema dolaska | poruka o grešci | putanja 4 |
| **TC-05** | `NakonOdlaska_OdbijaUnos` | evidentiran odlazak | poruka o grešci | P5(T) |
| **TC-06** | `NeispravanDatum_KoristiDanasnji` | datum "nije-datum" | današnji datum | putanja 11 |
| **TC-07** | `BezSpavanja_KreiraIzvjestajSaNulaMinuta` | null ili prazna vremena | 0 minuta | putanja 5 |
| **TC-08** | `SamoJednaStranaSpavanja_OdbijaUnos` | samo jedan dio vremena | poruka o grešci | putanja 6 |
| **TC-09** | `NeispravanFormat_OdbijaUnos` | "aa", 24, 60, -1 | poruka o grešci | putanja 7 |
| **TC-10** | `VanRaspona_OdbijaUnos` | 07:59, 16:01 | poruka o grešci | putanja 8 |
| **TC-11** | `KrajNijePoslijePocetka_OdbijaUnos` | 10:00–10:00, 10:00–09:59 | poruka o grešci | putanja 9 |
| **TC-12** | `IspravnoSpavanje_RacunaMinute` | 09:00–10:30, 08:00–16:00 | 90 i 480 minuta | putanja 10 |
| **TC-13** | `PonovljeniUnos_AzuriraBezDuplikata` | dva unosa za isti dan | jedan ažuriran zapis | putanja 12 |
| **TC-14** | `StatusObroka_SeParsira` | "abc", "99", null, ispravan | odgovarajući status | `ParseStatus` |
| **TC-15** | `NullTekstovi_SpremajuPrazanString` | null tekstovi | prazan string | `??` grane |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i rezultat Code Coverage alata** (15 metoda daje 33 slučaja po verziji; 165 za sve verzije):

![Testovi](dodatak_izvjestaju/ZuhraRamcilovic/testovi-165.png)

**Code Coverage** (coverlet, [coverage.cobertura.xml](dodatak_izvjestaju/ZuhraRamcilovic/coverage.cobertura.xml)):

| Dio koda (`SacuvajAktivnosti`, verzija 0) | Pokrivene linije | Line coverage | Branch coverage |
| :--- | :---: | :---: | :---: |
| Glavna metoda | 80 / 80 | 100% | 100% |
| `ImaUnosVremena` | 8 / 8 | 100% | 100% |
| `TryParseVrijeme` | 9 / 9 | 100% | 100% |
| `ParseStatus` | 3 / 3 | 100% | 100% |
| `VratiNaEvidencijuSaGreskom` | 8 / 8 | 100% | 100% |

Verzije 1–3 i refaktorisana glavna metoda također imaju 100% line i branch coverage.

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** BenchmarkDotNet 0.14.0 s `MemoryDiagnoser` (3 zagrijavanja, 10 iteracija, InMemory baza sa 100 i 1000 starijih zapisa)


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Vrijeme i memorija navedeni su za 100 / 1000 zapisa.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `939da45` | Početno stanje metode | 502,1 / 1048,2 | 122,50 / 523,50 | 36 | 31 |
| **1. Uklanjanje alokacije niza** | `0818581` | `params` niz zamijenjen s dva parametra. | 739,9 / 819,7 | 122,28 / 523,52 | 35 | 32 |
| **2. Jednokratno računanje konstanti** | `980c22c` | Granice spavanja postale su `static readonly` polja. | 390,0 / 1058,0 | 122,46 / 523,18 | 35 | 32 |
| **3. Projekcija upita** | `b1a8e11` | Upit dohvata samo tipove događaja, bez entiteta i sortiranja. | 455,2 / 894,7 | 120,87 / 521,45 | 35 | 32 |

![Benchmark](dodatak_izvjestaju/ZuhraRamcilovic/benchmark.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `b1a8e11`
 **Kratka analiza:** Pouzdano ubrzanje nije dokazano jer su greške mjerenja velike, a poredak verzija se mijenja s količinom podataka. Verzija 3 alocira do približno 1% manje memorije, dok su verzije 1 i 2 praktično iste kao original. McCabe je pao za 1 i MI porastao za 1 jer su `foreach` i `if` u verziji 1 zamijenjeni jednim `||`. Dobit je mala jer trošak upita i `DbContext`-a nadmašuje ove izmjene.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `29b6eb3`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Preduga metoda | Datum, dijete, spavanje, izvještaj i obroci izdvojeni u zasebne metode |
| **2.** | Guard Clause | Duboka ugniježđenost | Rani povrati u `ObradiSpavanje` |
| **3.** | Remove Duplicate Code | Duplicirani kod | Ponovljeni redirect zamijenjen metodom `VratiNaEvidenciju` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 35 | 7 | -28 |
| **Broj linija koda (LOC)** | 157 | 46 | -111 |
| **Indeks održavanja (MI)** | 32 | 51 | +19 |

 **Screenshot finalnog stanja Code Metrics alata:**

![Code Metrics poslije refaktoringa](dodatak_izvjestaju/ZuhraRamcilovic/metrike-refaktoring.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza:** Glavna metoda je znatno čitljivija jer sada prikazuje samo redoslijed koraka. McCabe glavne metode pao je s 35 na 7, a MI porastao s 32 na 51. Složenost nije nestala, nego je raspoređena na manje metode, od kojih najveća ima 10.
