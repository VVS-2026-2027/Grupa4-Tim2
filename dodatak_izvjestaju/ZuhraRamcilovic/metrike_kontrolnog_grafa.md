# Izračun metrika kontrolnog grafa – prije i poslije

## 1. Korištene metrike

Za poređenje kontrolnih grafova korištene su sljedeće metrike:

- **N – broj čvorova:** svi procesni čvorovi, uslovni čvorovi, čvorovi greške/odgovora te početni i završni čvor.
- **E – broj grana:** broj usmjerenih veza između čvorova.
- **P – broj predikatnih čvorova:** broj uslovnih čvorova (rombova), odnosno mjesta na kojima se tok grananja.
- **V(G) – ciklomatska složenost:** broj nezavisnih puteva kroz graf.

Ciklomatska složenost računa se formulom:

\[
V(G) = E - N + 2
\]

Za povezani kontrolni graf s jednim ulazom i jednim izlazom može se provjeriti i formulom:

\[
V(G) = P + 1
\]

Broj regija u kontrolnom grafu jednak je ciklomatskoj složenosti.

## 2. Kontrolni graf prije izmjena

Prije izmjena korišten je graf sa oznakama **S**, **P1–P12**, **B1–B12**, **R1–R10** i **X**.

### Brojanje elemenata

- Predikatni čvorovi: P1–P12, ukupno **12**.
- Ostali procesni čvorovi: S i B1–B12, ukupno **13**.
- Čvorovi rezultata/greške: R1–R10, ukupno **10**.
- Završni čvor: X, ukupno **1**.

Ukupan broj čvorova:

\[
N = 12 + 13 + 10 + 1 = 36
\]

Broj grana, prema prikazanom toku i grananjima:

\[
E = 47
\]

Ciklomatska složenost:

\[
V(G) = E - N + 2 = 47 - 36 + 2 = 13
\]

Provjera preko broja predikatnih čvorova:

\[
V(G) = P + 1 = 12 + 1 = 13
\]

**Rezultat prije izmjena:** 36 čvorova, 47 grana, 12 predikatnih čvorova i ciklomatska složenost 13.

## 3. Kontrolni graf poslije izmjena

Poslije izmjena korišten je graf sa šest uslovnih čvorova **P1–P6**.

### Brojanje elemenata

- Predikatni čvorovi: P1–P6, ukupno **6**.
- Procesni čvorovi: dohvat korisnika, dohvat odgajatelja, datum i dohvat djeteta, provjera dozvole, obrada spavanja, dohvat izvještaja i popunjavanje, prazan string, napomena te spremanje i redirect, ukupno **9**.
- Čvorovi rezultata/greške: Unauthorized, Forbid, NotFound i dva čvora „greska“, ukupno **5**.
- Završni čvor: kraj, ukupno **1**.

Ukupan broj čvorova:

\[
N = 6 + 9 + 5 + 1 = 21
\]

Broj grana, prema prikazanom toku i grananjima:

\[
E = 26
\]

Ciklomatska složenost:

\[
V(G) = E - N + 2 = 26 - 21 + 2 = 7
\]

Provjera preko broja predikatnih čvorova:

\[
V(G) = P + 1 = 6 + 1 = 7
\]

**Rezultat poslije izmjena:** 21 čvor, 26 grana, 6 predikatnih čvorova i ciklomatska složenost 7.

## 4. Poređenje prije i poslije

| Metrika | Prije izmjena | Poslije izmjena | Razlika |
|---|---:|---:|---:|
| Broj čvorova (N) | 36 | 21 | −15 |
| Broj grana (E) | 47 | 26 | −21 |
| Predikatni čvorovi (P) | 12 | 6 | −6 |
| Ciklomatska složenost V(G) | 13 | 7 | −6 |
| Broj regija | 13 | 7 | −6 |

### Procentualna promjena ciklomatske složenosti

\[
\frac{13 - 7}{13} \times 100 \approx 46,15\%
\]

Ciklomatska složenost smanjena je za približno **46,15%**.

## 5. Zaključak

Nakon izmjena kontrolni graf ima manje čvorova i grana, a broj predikatnih čvorova smanjen je sa 12 na 6. Ciklomatska složenost smanjena je sa 13 na 7, što znači da je smanjen broj nezavisnih puteva kroz prikazani tok programa. Prema tome, nova verzija grafa ima jednostavniju strukturu grananja i zahtijeva manje nezavisnih testnih puteva za pokrivanje svih grana odlučivanja.

**Napomena o brojanju:** Čvorovi sa istim nazivom „greska“ računati su kao dva odvojena čvora jer se na dijagramu pojavljuju na različitim mjestima. Svaki pravougaonik/zaobljeni pravougaonik i svaki romb računat je kao zaseban čvor. Izračun se odnosi na prikazane dijagrame, a ne na broj linija koda.
