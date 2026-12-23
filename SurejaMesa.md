# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Sureja Meša
* **Broj indeksa:** [DOPUNITI BROJ INDEKSA]
* **Tim / Grupa:** Grupa 4 – Tim 2
* **Analizirana metoda:** `ObavijestController.PosaljiObavijest(PosaljiObavijestInputModel input)` — POST verzija

> Putanje priloga su relativne u odnosu na ovaj fajl u korijenu repozitorija. Radna grana je `projekat-2-Sureja`; konačna predaja ide na zajedničku granu `projekat-2`.

## 0. Proširenje metode

Metoda nije proširivana jer početna ciklomatska kompleksnost iznosi 25 prema Visual Studio Code Metrics, što je više od traženog minimuma 7. Sadrži izbor primalaca, dvije `foreach` petlje, kreiranje zapisa i brojanje ishoda slanja e-mailova.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `a3118182a2d2133995c9a365b582a33ff133913a`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost V(G)** | 22 za glavni CFG; 25 sintaktičkim brojanjem cijelog tijela | 25 | Glavni CFG prikazuje upite kao operacije; sintaktičko brojanje uključuje još tri `&&` operatora iz LINQ predikata. |
| **Broj linija koda (LOC)** | – | 123 izvorne / 52 izvršive | Početni screenshot; kasniji raspored koda mijenja izvorni LOC. |
| **Indeks održavanja (MI)** | – | 35 | – |
| **Dubina nasljeđivanja / Coupling** | – | Coupling 37 | Dubina nije prikazana u redu metode. |

Za glavni graf: **N = 54, E = 74, p = 1**, pa je **V(G) = E − N + 2p = 74 − 54 + 2 = 22**. Sintaktičko brojanje daje **1 + 11 if + 2 foreach + 4 ternarna izraza + 5 operatora && + 2 operatora ?? = 25**; tri od pet `&&` nalaze se u predikatima upita. Ovi rezultati imaju različit obuhvat: prikazani glavni CFG sam po sebi ne dokazuje 25 nezavisnih puteva, a pune kompleksnosti zasebnih lambda grafova ne sabiraju se s 22 radi dobijanja 25.

### 1.2. Kontrolni graf i IDE Code Metrics

* **Kontrolni graf (CFG):** Prilog ispod je računarski prikaz; obrazac posebno traži i rukom nacrtan graf, za koji u dostavljenim dokazima nema fotografije.

![Računarski prikaz glavnog kontrolnog grafa](dodatak_izvjestaju/SurejaMesa/kontrolni-graf.png)

* **Screenshot IDE Code Metrics alata:**

![Početne metrike](dodatak_izvjestaju/SurejaMesa/pocetne-metrike.png)

* **Raspisane putanje u kontrolnom grafu:**

Brojevi se odnose na graf sa čvorovima 1–54. Oznake A/B/C samo povezuju dijelove; ponavljanje brojeva u istoj putanji označava ponavljanje petlje. Sljedeće putanje rekonstruisane su iz ulaza testova i koda, a ne iz instrumentiranog zapisa svakog pojedinačnog čvora.

**T01:**

`1 → 2 → 3 → 4 → 54`

**T02:**

`1 → 2 → 3 → 5 → 6 → 7 → 54`

**T03:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T04:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 13 → 14 → 15 → 16 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T05:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 13 → 18 → 19 → 20 → 54`

**T06:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 13 → 14 → 15 → 18 → 19 → 20 → 54`

**T07:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 17 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T08:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 11 → 12 → 17 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T09:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 19 → 20 → 54`

**T10:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 41 → 42 → 43 → 38 → 45 → 46 → 48 → 53 → 54`

**T11:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 24 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 41 → 42 → 43 → 38 → 45 → 46 → 48 → 53 → 54`

**T12:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 41 → 42 → 44 → 38 → 45 → 49 → 50 → 53 → 54`

**T13:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 40 → 38 → 45 → 49 → 50 → 53 → 54`

**T14:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 40 → 38 → 45 → 49 → 50 → 53 → 54`

**T15:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 40 → 38 → 45 → 49 → 50 → 53 → 54`

**T16:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 22 → 23 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 37 → 38 → 39 → 41 → 42 → 43 → 38 → 39 → 41 → 42 → 44 → 38 → 39 → 40 → 38 → 45 → 46 → 47 → 53 → 54`

**T17:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 29 → 31 → 32 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T18:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 29 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T19:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 32 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T20:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

**T21:**

`1 → 2 → 3 → 5 → 6 → 8 → 9 → 10 → 18 → 21 → 24 → 25 → 26 → 27 → 28 → 30 → 31 → 33 → 34 → 27 → 35 → 36 → 52 → 53 → 54`

Za T16 naveden je reprezentativan redoslijed „uspjeh, neuspjeh, prazna adresa”; pošto upit nema `OrderBy`, redoslijed tri tijela e-mail petlje može biti drugačiji, a provjereni skup primalaca i brojači ostaju isti. T13–T15 imaju istu putanju, ali različite podatke adrese; T03/T04/T07/T08 razlikuju izbor primalaca, dok T20/T21 imaju istu putanju uz različite ulaze teksta odnosno kanala.

**Nezavisne putanje:** strukturna kompleksnost glavnog CFG-a je 22, ali 21 testni slučaj nije isto što i bazni skup 21 ili 22 nezavisne putanje. Postoje zavisne odluke i strukturne putanje koje nisu izvršive: npr. iz čvora 21 preko grane Ne ne može se dobiti Da pri ponovnoj provjeri istog `PutemEmaila` u čvoru 24, a poslije provjere neprazne liste prva petlja ne može imati početnih nula prolaza. U e-mail dijelu kombinacija `poslanoBroj == 0` i `neuspjelo == 0` također nije dostižna; zato se prikazuje skup izvedivih reprezentativnih putanja, bez tvrdnje o potpunom izvršivom baznom skupu veličine 22 ili svim mogućim ponavljanjima petlji.

### 1.3. Diskusija kvaliteta koda

Kompleksnost 25 pokazuje da metoda ima mnogo odluka i zahtijeva pažljivo testiranje. MI 35 i 52 izvršive linije ukazuju na metodu koja objedinjuje izbor primalaca, spremanje i slanje poruka. Zato su odvojeno provedeni tuning radi performansi i refaktoring radi čitljivosti.

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `8ca1a1123c5f36c38d7a34dbcbf779fafa357f11` — verzija s dokazom pokrivenosti i prethodno implementiranim 21 slučajem.

Testovi su u `eVrticSistem.Tests/Sureja/PosaljiObavijestTests.cs`. Korišteni su MSTest, Moq i EF Core InMemory; svaki slučaj dobija zasebnu bazu, a e-mail servis je zamijenjen mock objektom.

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? | Obrazloženje / stvarno dokazani obuhvat | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Izmjereno 91/91 pokrivenih linija (100% line coverage); to ne predstavlja zasebno mjerenje svakog iskaza. | Svi testovi T01–T21. |
| **Branch (Decision) coverage** | Da | 41/42 ishoda (97,62%); nepokriveni ishod je nedostižan pri normalnom toku, obrazložen u 2.3. | T01–T21. |
| **Condition coverage** | Da | Pojedinačni ishodi i kratki spoj prikazani su u tabelama ispod; uslovi u LINQ upitima provjeravaju se uključivanjem/isključivanjem testnih zapisa. | `PosaljiObavijest_RezervniIzbor_BiraRoditeljeVlastitihGrupa`, `PosaljiObavijest_EmailUspjesan_SpremaEmailKanal`, `PosaljiObavijest_ObaKanalaIskljucena_IpakSpremaAplikaciju`, T04. |
| **MCDC coverage** | Da, za složene odluke | Ručna analiza parova po masking MC/DC kriteriju prikazana je ispod; nije mjeren automatski MCDC i ne tvrdi se strict unique-cause pokrivenost zavisnih uslova. | T07/T08/T04 i T10/T11/T03; testni zapisi iz T04 i T07/T08. |
| **Loop coverage** | Da | Prva petlja: ulaz prekinut prije petlje za 0 primalaca, zatim 1, 2 i 3 prolaza; druga: preskočena kada e-mail nije odabran, te 1 i 3 prolaza. Nema zadane maksimalne veličine liste; međusobna zavisnost i ograničenja objašnjeni su ispod. | T03, T09, T10–T16. |
| **Data flow coverage** | Da | Odabrani definition–use parovi navedeni su ispod i povezani s testovima; nije mjeren postotak svih mogućih DU putanja. | T03, T10, T12, T16, T17–T21. |
| **Path coverage** | Da, ograničeno | Testirane su reprezentativne putanje; potpuna pokrivenost svih brojeva ponavljanja nije ostvarena. | T01–T21 i putanje iz 1.2. |

#### Provjera složenih uslova i masking MC/DC

Oznake: **T** = true, **F** = false, **—** = uslov nije evaluiran zbog kratkog spoja. Ručna analiza posmatra konkretne odluke i očekivano članstvo u rezultatu upita; coverage XML sam ne daje dokaz MCDC-a za expression-tree predikate.

**Izbor grupe:** A = `Prima != null`, B = `Prima.StartsWith("grupa:")`, odluka D = A && B.

| Slučaj | A | B pri izvršavanju | D | Posljedica |
| :--- | :---: | :---: | :---: | :--- |
| T04: grupa:10 | T | T | T | Obrada izabrane grupe |
| T08: drugo | T | F | F | Rezervni izbor |
| T07: null | F | — | F | Rezervni izbor bez poziva StartsWith |

Par T04/T08 izoluje utjecaj B uz A=T. Par T04/T07 daje promjenu D usljed A uz maskirani B; nije strict unique-cause par s fiksiranim B jer `StartsWith` na null nije definisan. To ograničenje treba razlikovati od nedostatka testa za null.

**Prvi izbor kanala:** A = `PutemEmaila`, B = `PutemAplikacije`, D = A && B.

| Slučaj | A | B zadano / evaluirano | D |
| :--- | :---: | :---: | :---: |
| T10 | T | T / T | T |
| T11 | T | F / F | F |
| T03 | F | T / — | F |
| T21 | F | F / — | F |

T10/T11 provjerava B, a T10/T03 provjerava A uz zadano B=T, koje se u drugom slučaju ne evaluira zbog kratkog spoja. Ovo je nezavisni utjecaj na **prvu odluku**, ne na konačan kanal: B ne mijenja konačan kanal jer drugi ternarni izraz ponovo provjerava `PutemEmaila`; T10 i T11 zato oba moraju dati EMAIL.

**Filter odabrane grupe (T04):** A = `GrupaId == grupaId`, B = `Roditelj != null`.

| Dijete | A | B zadano / evaluirano | A && B | Očekivani izbor |
| :--- | :---: | :---: | :---: | :--- |
| 101/103: vlastita grupa i roditelj | T | T / T | T | Uključeno |
| 104: druga grupa i roditelj | F | T / — | F | Isključeno |
| 105: vlastita grupa bez roditelja | T | F / F | F | Isključeno |

Poređenja 101/104 i 101/105 pokazuju utjecaj A i B na uključivanje zapisa uz maskiranje neevaluiranih dijelova. Dijete 102 dodatno provjerava da isti roditelj ne dobije duplikat obavijesti.

**Rezervni filter (T07/T08):** A = `GrupaId.HasValue`, B = `moja.Contains(GrupaId.Value)`, C = `Roditelj != null`.

| Dijete | A | B | C pri izvršavanju | A && B && C |
| :--- | :---: | :---: | :---: | :---: |
| 101/103: vlastita grupa i roditelj | T | T | T | T |
| 104: tuđa grupa | T | F | — | F |
| 105: bez grupe | F | — | — | F |
| 106: vlastita grupa bez roditelja | T | T | F | F |

101/104 pokazuje utjecaj B, 101/106 utjecaj C, a 101/105 promjenu D usljed A uz maskirane B/C. Za `HasValue` i `Value` postoji zavisnost: B se ne može smisleno evaluirati kada je A=F, pa se ne tvrdi strict unique-cause par za A. Assert provjera tačnog skupa primalaca u ovim testovima provjerava posljedice filtera, bez izmišljanja dodatnih pokretanja.

Ostale odluke imaju jedan uslov: T01/T02/T03 za postojanje korisnika/odgajatelja, T04/T05 za TryParse, T04/T06 za vlasništvo grupe, T03/T09 za praznu listu, T03/T10 za slanje e-maila, T10/T13–T15 za praznu adresu, T10/T12 za uspjeh servisa, te T10/T12/T16 za brojače završnih poruka. T17–T20 uz T03 provjeravaju oba ishoda null zamjene naslova i sadržaja; jedan neizvodiv ishod završne poruke obrazložen je u 2.3.

#### Pokrivenost petlji

| Petlja | Preskakanje / 0 izvršenih tijela | 1 prolaz | 2 prolaza | 3 prolaza |
| :--- | :--- | :--- | :--- | :--- |
| Kreiranje zapisa, čvor 27 | T09 završava prije petlje | T10–T15, T17–T21 | T03/T04/T07/T08 | T16 |
| Slanje e-mailova, čvor 38 | T03 preskače cijeli e-mail blok | T10–T15 | Nije poseban slučaj u sadašnjem skupu | T16 |

Petlje nisu ugniježđene, ali koriste istu listu pa njihove veličine nisu nezavisne: kada je slanje e-maila uključeno i metoda dođe do druge petlje, obje obrađuju isti broj primalaca. `continue` preskače slanje za pojedinu adresu, ali ne uklanja njenu iteraciju; to provjeravaju T13–T16. Nula tijela zbog ranog izlaza ili preskakanja bloka nije isto što i prvi false ishod već dosegnute provjere petlje; početno prazna lista na tim provjerama nije dostižna poslije provjere u čvoru 18. Specifikacija ne zadaje maksimalni n, pa se ne izmišljaju testovi n−1/n/n+1; prikazani konkretni obuhvat ne tvrdi izvršenje svake preporučene veličine za obje petlje.

#### Tok podataka: odabrani definition–use parovi

| Varijabla | Definicija / promjena u CFG-u | Upotreba | Test i provjera |
| :--- | :--- | :--- | :--- |
| `primaoci` | Prazna lista 8; rezultat upita 10, 16 ili 17 | Provjera 18; petlje 27 i 38 | T03/T04/T07/T08 provjeravaju tačne ID-eve; T05/T06/T09 provjeravaju prazni rezultat. |
| `kanal` | 23 = EMAIL; 25 = APLIKACIJA | Spremanje u zapis 34 | T03, T10/T11 i T21 provjeravaju oba kanala i sve četiri kombinacije zastavica. |
| `trenutak` | Jedna dodjela u 26 | DatumKreiranja i DatumSlanja svakog zapisa u 34 | T03 provjerava iste datume unutar i između dva zapisa; T16 isti trenutak za tri zapisa. |
| `poslanoBroj` | Inicijalizacija 37; povećanje 43 | Odluka 45 i broj u završnoj poruci 47/48 | T10 očekuje 1; T12–T15 očekuju granu bez uspješnih; T16 očekuje 1 uspjeh. |
| `neuspjelo` | Inicijalizacija 37; povećanja 40 i 44 | Odluke 46/49 i poruke 47/50 | T10 bez neuspjeha; T12 neuspjeh servisa; T13–T15 prazna adresa; T16 ukupno 2 neuspjeha. |
| `naslov` / `sadržaj` zapisa | Izbor vrijednosti 29/30 i 32/33 | Konstrukcija zapisa 34 | T17–T20 provjeravaju null zamjene, očuvani tekst i prazni string. |

Ovo je ručna analiza odabranih DU veza, a ne rezultat alata za potpuno all-defs/all-uses mjerenje. Uspješni testovi potvrđuju navedene provjere podataka i izlaza; ne dodjeljuje se izmišljeni postotak DU pokrivenosti.

### 2.2. Dizajnirani testni slučajevi (Pregled)

Nazivi ispod pripadaju klasi `PosaljiObavijestTests`; `DataRow` vrijednosti predstavljaju zasebne slučajeve.

| ID testa | Naziv unit test metode u kodu | Ulaz / priprema | Očekivano ponašanje | Grana / segment CFG-a |
| :--- | :--- | :--- | :--- | :--- |
| T01 | `PosaljiObavijest_KorisnikNePostoji_VracaUnauthorized` | Korisnik null | Unauthorized, bez zapisa/slanja | P1 |
| T02 | `PosaljiObavijest_OdgajateljNePostoji_VracaForbid` | Korisnik postoji, odgajatelj ne postoji | Forbid | P2 |
| T03 | `PosaljiObavijest_SviRoditelji_SpremaDvijeObavijesti` | svi, dva roditelja, bez e-maila | Dva zapisa, isti trenutak, kanal APLIKACIJA | 9→10; dvije iteracije 27; 36→52 |
| T04 | `PosaljiObavijest_VlastitaGrupa_BiraRazliciteRoditelje` | grupa:10, vlastita grupa, duplikati i isključeni zapisi | Dva različita roditelja | 13→14→15→16 |
| T05 | `PosaljiObavijest_NeispravanIdGrupe_NeSpremaObavijesti` | grupa:abc | Greška, bez rezervnog izbora | P4 |
| T06 | `PosaljiObavijest_TudjaGrupa_NeSpremaObavijesti` | grupa:20, tuđa grupa | Greška, bez slanja | P5 |
| T07 | `PosaljiObavijest_RezervniIzbor_BiraRoditeljeVlastitihGrupa` | Prima null | Različiti roditelji iz vlastitih grupa | 11→17 |
| T08 | Ista metoda kao T07 | Prima drugo | Isti rezervni izbor | 11→12→17 |
| T09 | `PosaljiObavijest_NemaRoditelja_VracaPorukuOGresci` | svi, nema roditelja | Greška i rani izlaz | P3 |
| T10 | `PosaljiObavijest_EmailUspjesan_SpremaEmailKanal` | Email true, aplikacija true, SendAsync true | Jedan zapis i tačan sadržaj e-maila | 21→22→23; 42→43; 46→48 |
| T11 | Ista metoda kao T10 | Email true, aplikacija false | Isto slanje i kanal EMAIL | 22→24→23 |
| T12 | `PosaljiObavijest_EmailNeuspjesan_PrikazujeNeuspjeh` | SendAsync false | Zapis ostaje POSLANA, poruka o neuspjehu | 42→44; 49→50 |
| T13–T15 | `PosaljiObavijest_PrazanEmail_PreskaceSlanje` | Email null / prazan / razmaci | Zapis spremljen, servis nije pozvan | 39→40→38 |
| T16 | `PosaljiObavijest_MijesaniIshodi_PrikazujeTacneBrojace` | Jedan uspjeh, jedan neuspjeh, jedna prazna adresa | Tri zapisa, dva poziva, brojači 1/2 | 40, 43, 44; 46→47 |
| T17–T20 | `PosaljiObavijest_NullIliPrazanTekst_SpremaOcekivaneVrijednosti` | (null,null), (null,Poruka), (Naslov,null), (prazno,prazno) | Null se zamjenjuje praznim stringom | 28→29/30 i 31→32/33 |
| T21 | `PosaljiObavijest_ObaKanalaIskljucena_IpakSpremaAplikaciju` | Oba kanala false | Postojeće ponašanje: kanal APLIKACIJA | 21→24→25; 36→52 |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Rezultat:** 21 uspješan, 0 neuspješnih i 0 preskočenih slučajeva za originalnu verziju; isti skup od 21 slučaja uspješno je izvršen za V1, V2, V3 i završnu refaktorisanu verziju.

**Dokaz Code Coverage:** [coverage.cobertura.xml](dodatak_izvjestaju/SurejaMesa/coverage.cobertura.xml).

POST metoda je u XML-u predstavljena async klasom `EVrtic.Controllers.ObavijestController/<PosaljiObavijest>d__16`, metodom `MoveNext`; njena pokrivenost linija je **100% (91/91)**, a grana **97,62% (41/42)**. Nepokrivena je false grana provjere `neuspjelo > 0` u dijelu gdje je `poslanoBroj == 0` (linija 383 u toj verziji izvještaja): neprazna lista i obrada svakog roditelja znače da barem jedan pokušaj mora biti neuspješan kada nijedan nije uspješan. Izvorni brojevi linija mogu se promijeniti nakon dodavanja novih verzija i formatiranja; XML je dokaz ranije verzije, a ne novo mjerenje završnog koda.

Dostavljeni screenshotovi izvršavanja (preuzeti iz razgovora i uključeni u paket priloga):

![Original: 21 uspješan slučaj i generisan coverage XML](dodatak_izvjestaju/SurejaMesa/testovi-v0.png)

![V1: 21 uspješan slučaj](dodatak_izvjestaju/SurejaMesa/testovi-v1.png)

![V2: 21 uspješan slučaj](dodatak_izvjestaju/SurejaMesa/testovi-v2.png)

![V3: 21 uspješan slučaj](dodatak_izvjestaju/SurejaMesa/testovi-v3.png)

![Refaktoring: 21 uspješan slučaj](dodatak_izvjestaju/SurejaMesa/testovi-refaktoring.png)

Testovi direktno pozivaju metode: ne provjeravaju izvršavanje MVC atributa za autorizaciju/antiforgery, stvarni SMTP ili ponašanje SQL Server providera.

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** MSTest, `Stopwatch.GetTimestamp()` i `GC.GetTotalAllocatedBytes(true)`; Release konfiguracija, 5 zagrijavanja i 100 mjerenih poziva po verziji, 500 roditelja, `Prima = "svi"`, e-mail isključen.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Vrijednosti vremena i memorije u tabeli su iz istog završnog pokretanja četiri verzije; commit svake faze označava implementaciju te verzije, dok završni commit V3 sadrži zajedničko mjerenje. Početni benchmark V0 sačuvan je u commitu `217d24e`.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme (ms/poziv) | Alocirano (B/poziv) | McCabe | MI |
| :--- | :--- | :--- | ---: | ---: | ---: | ---: |
| **0. Baseline** | `a3118182a2d2133995c9a365b582a33ff133913a` | Originalna metoda, sačuvana kao V0. | 11,337 | 4.704.259 | 25 | 35 |
| **1. AsNoTracking** | `c91187d0ab71b1e443a511c43bfb25778d83f2bc` | V1 izbjegava EF praćenje učitanih primalaca. | 3,152 | 3.033.882 | 25 | 36 |
| **2. Iznošenje izraza iz petlji** | `9fd167148e224d4444ea11c466f16627ec0dc74d` | V2 jednom priprema naslov, sadržaj i zajedničke dijelove e-maila. | 3,131 | 3.033.954 | 25 | 35 |
| **3. Projekcija potrebnih svojstava** | `dcb1d99bb5fb86e6f479632bb2685217319c23de` | V3 učitava Id, ImePrezime i Email u `ObavijestPrimalacPodaci`. | 2,887 | 2.801.713 | 25 | 34 |

![Zajedničko mjerenje V0, V1 i V2](dodatak_izvjestaju/SurejaMesa/performanse-v0-v1-v2.png)

![Mjerenje V3](dodatak_izvjestaju/SurejaMesa/performanse-v3.png)

![Metrike V1](dodatak_izvjestaju/SurejaMesa/metrike-v1.png)

![Metrike V2](dodatak_izvjestaju/SurejaMesa/metrike-v2.png)

![Metrike V3](dodatak_izvjestaju/SurejaMesa/metrike-v3.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `dcb1d99bb5fb86e6f479632bb2685217319c23de`

U završnom pokretanju V3 ima najkraće prosječno vrijeme i najmanje alociranih bajtova, dok je razlika V1–V2 mala i ne pokazuje pouzdano dodatno ubrzanje. Kompleksnost svih tuning verzija ostaje 25 jer su odluke zadržane, dok MI varira od 34 do 36. Mjerenje koristi EF InMemory i isključen e-mail, pa ne dokazuje performanse SQL Servera niti korist izmjene pripreme e-mailova. Alokacije su procesne tokom poziva, rezultat potiče iz jednog skupa mjerenja bez intervala pouzdanosti, a priprema, čišćenje i provjere rezultata nisu uračunati.

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `fe4b93ef4704dc6604d72cd42e5faa8f9e091246`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| 1 | Extract Method | Routine Level: **Extract a routine**, slajdovi 24–25 | Izdvojene metode za primaoce, spremanje, e-mailove i poruke. |
| 2 | Uklanjanje ponavljanja projekcije | **Code is duplicated**, slajd 4; **Extract a routine**, slajd 24 | `ProjektujPrimaoce` objedinjuje istu projekciju svojstava. |
| 3 | Guard clauses | Statement Level: **Return as soon as you know the answer...**, slajdovi 21 i 23 | Neispravan ili nedozvoljen ID grupe odmah vraća praznu listu. |
| 4 | Pojednostavljenje izbora kanala | Routine Level: **Substitute a simple algorithm for a complex algorithm**, slajdovi 24–25 | Dva ternarna izbora i && zamijenjeni su izborom prema `PutemEmaila`, uz isto ponašanje za sva četiri para vrijednosti. |
| 5 | Razdvajanje upita i izmjena | Routine Level: **Separate query operations from modification operations**, slajdovi 24–25 | Izbor primalaca i spremanje zapisa imaju odvojene metode. |

Završna verzija je u `eVrticSistem/Controllers/ObavijestRefaktoringController.cs`, a metoda se zove `PosaljiObavijestRefaktorisano`. Klasa ima `[NonController]`: koristi se za direktne testove i poređenje, dok originalna MVC ruta i V0–V3 ostaju u starom kontroleru; završna verzija još nije preuzela web rutu.

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

Tabela poredi V3 s glavnom metodom završne verzije; izdvojene metode prikazane su zasebno ispod.

| Metrika (Code Metrics) | Poslije tuninga: V3 | Poslije refaktoringa: glavna metoda | Promjena |
| :--- | ---: | ---: | ---: |
| **Ciklomatska kompleksnost** | 25 | 5 | −20 |
| **Izvorne linije (LOC)** | 171 | 51 | −120 |
| **Izvršive linije** | 54 | 18 | −36 |
| **Indeks održavanja** | 34 | 53 | +19 |
| **Class Coupling** | 36 | 26 | −10 |

| Metoda završne verzije | McCabe | MI |
| :--- | ---: | ---: |
| `PosaljiObavijestRefaktorisano` | 5 | 53 |
| `OdrediPrimaoceAsync` | 9 | 52 |
| `ProjektujPrimaoce` | 1 | 80 |
| `SpremiObavijestiAsync` | 5 | 63 |
| `PosaljiEmailoveAsync` | 4 | 57 |
| `NapraviPorukuSlanja` | 4 | 76 |
| `PreusmjeriNaObavijesti` | 1 | 96 |

Zbir kompleksnosti ovih sedam metoda je 29, a klasa s konstruktorom ima 30; to nije direktno poredivo s kompleksnošću jedne početne metode jer svaka izdvojena metoda ima svoju osnovnu vrijednost 1. Zato smanjenje glavne metode na 5 ne znači da je sva preostala logika nestala.

![Metrike nakon refaktoringa](dodatak_izvjestaju/SurejaMesa/metrike-refaktoring.png)

### 4.3. Zaključak o refaktoringu

Glavna metoda sada prikazuje redoslijed koraka, a detalji su u manjim imenovanim metodama. Njena kompleksnost je smanjena sa 25 na 5, a MI povećan sa 34 na 53, uz zaseban prikaz složenosti pomoćnih metoda. Svih 21 postojećih slučajeva prošlo je i za završnu verziju, što potvrđuje očuvanje provjerenog ponašanja, ali ne predstavlja dokaz ispravnosti svih mogućih ulaza i integracija.
