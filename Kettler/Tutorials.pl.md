# Kettler 1.3 · Osiem ćwiczeń z edytorem

**Nowość w 1.3** · [English](Lettering.en.md) · [Jak zmienić nazwę prowincji na mapie](Lettering.pl.md)

[English](Tutorials.en.md) · [Instrukcja obsługi](README.md) · [Wydania Kettlera](https://github.com/Bezimienny111/MagellanFTG/releases)

Przykłady wykonaliśmy w **Gloriana_WatK4 → 1337 – Alternate Destinies**. Zmiany są fikcyjne. Otwórz scenariusz **.eeg** lub **.eug**, aby mieć dostęp do obu modułów. W innym modzie dobierz własne ID, tagi i współrzędne. Zrzuty przedstawiają angielski interfejs. Przycisk **PL** w prawym górnym rogu włącza polskie napisy.

| Moduł | Wybierz ćwiczenie |
| --- | --- |
| Scenariusz | [1. Kontrola](#1-kontrola) · [2. Skarbiec](#2-skarbiec) · [3. Dyplomacja](#3-dyplomacja) · [4. Eksport](#4-eksport) |
| Mapa | [5. Linia i pędzel](#5-linia-i-pędzel) · [6. Podział prowincji](#6-podział-prowincji) · [7. Obiekty](#7-obiekty) · [8. Właściciel i miasto](#8-właściciel-i-miasto) |

## 1. Kontrola

Oddaj Węgrom kontrolę nad Sandomierzem. Polska zachowa prowincję i miasto.

1. Wybierz **Scenariusz**. Naciśnij **Ctrl + F**, wpisz `229` i kliknij **Znajdź**. Sprawdź, czy po prawej widzisz Sandomierz.
2. W zakładce **Prowincja** zostaw `POL` w polu **Właściciel**. W polu **Kontrola** wybierz `HUN`. Zatwierdź przez **Ctrl + Enter**.
3. Na górnym pasku przełączaj warstwy **Właściciele** i **Kontrola**. Zaznaczona prowincja pozostaje podświetlona. Oba tagi możesz odczytać z panelu po prawej.

![Sandomierz z polskim właścicielem i kontrolą Węgier.](screenshots/07-Control.png)

**Sprawdź powiązane pliki.** Otwórz **Źródła**. Właściciel i miasto wciąż pochodzą z `1337_pol.inc`, a kontrola z `1337_hun.inc`. Edytor sam aktualizuje obydwa pliki.

![Panel źródeł pokazuje osobno pliki właściciela, kontrolującego i miasta.](screenshots/08-Sources.png)

## 2. Skarbiec

1. Z zaznaczonym Sandomierzem kliknij **Kraje**. Edytor wybiera właściciela prowincji, więc w lewym górnym rogu powinno pojawić się `POL`.
2. W polu **Skarbiec** zmień `500` na `525`. Pozostałe wartości zostaw bez zmian. Przy liczbach ułamkowych stosuj kropkę.
3. Kliknij **Zastosuj** i otwórz **Kraje** ponownie. Sprawdź, czy widzisz `525`, i zamknij okno.

![Okno państw z wybraną Polską i wartością skarbca 525.](screenshots/09-Treasury.png)

**Wskazówka.** Zatwierdź zmiany przed wyborem innego państwa. Zmiana tagu wczytuje pola od nowa.

## 3. Dyplomacja

Zmień wartość relacji z Węgrami zapisaną w polskim pliku.

1. Otwórz **Struktura**. W gałęzi **Państwa** rozwiń dwuklikiem **country POL → diplomacy** i wybierz **relation HUN**.
2. Upewnij się, że obok `tag` widnieje `HUN`. W wierszu `value`, w kolumnie **Wartość**, zmień `150` na `125`.
3. Kliknij **Zastosuj pola** przed przejściem do innego bloku. Otwórz ponownie tę samą gałąź i sprawdź wynik.

![Blok relacji Polski z Węgrami z zaznaczoną wartością 125.](screenshots/10-Diplomacy.png)

Zmiana dotyczy jednego wpisu. Jeśli scenariusz zawiera również relację z Polską w pliku Węgier, sprawdź ją osobno.

## 4. Eksport

1. Kliknij **Zmiany**. Wpisz `525` i wybierz **Szukaj dalej**. Minus oznacza poprzednią treść, a plus pokazuje nową.
2. Po ćwiczeniach 1–3 raport powinien pokazać **0 zmienionych pikseli i 2 pliki tekstowe**. Odszukaj ID 229 na listach `controlledprovinces`. Powinno zniknąć z polskiej i pojawić się na węgierskiej. Sprawdź skarbiec i relację.
3. Jeśli coś się nie zgadza, zamknij raport. Cofaj kolejne operacje przez **Ctrl + Z** i ponownie otwórz **Zmiany**.
4. Wciśnij **Ctrl + S**. W folderze **Mods** podaj nową nazwę, np. `ScenarioLab`. Potwierdź zapis. Obok katalogu powstanie plik `mod_ScenarioLab.txt`.

![Raport ze zmianami w plikach Węgier i Polski oraz podświetloną kwotą 525.](screenshots/11-Review.png)

**Sprawdź kopię.** Po zapisie nadal masz otwarty oryginał. Przez **Ctrl + O** wybierz scenariusz z `ScenarioLab\Scenarios`. Zweryfikuj kontrolę, skarbiec i relację. Przed rozpoczęciem kampanii wczytaj kopię w grze.

## 5. Linia i pędzel

Do ćwiczeń z mapą otwórz ponownie oryginalny scenariusz. Zmiany mapy obejmą wszystkie scenariusze w wyeksportowanym modzie.

**Zaznaczona prowincja otrzyma obszar.** Po włączeniu ograniczenia pierwszy punkt wyznacza prowincję, z której pobierzesz piksele.

1. Znajdź Kraków (`230`), kliknij go dwukrotnie i wybierz **Zmień kształt i granice → Linia**. Przybliż granicę z Sandomierzem (`229`).
2. Ustaw **Promień** na `5` i zaznacz **Tylko ID pod pierwszym punktem**. Zacznij tuż za granicą po stronie Sandomierza. Dodaj cztery kolejne punkty. Paski wskazują obszar, który otrzyma Kraków.
3. Przeciągaj punkty, aby poprawić przebieg linii. **Shift + klik** wstawia punkt, **Alt + klik** go usuwa. Sprawdź, czy nie zostawiasz odciętego fragmentu. W tym ćwiczeniu naciśnij **Esc**, aby odrzucić podgląd.

![Linia z pięciu punktów przy promieniu 5. Podgląd obejmuje 751 pikseli.](screenshots/12-Line.png)

4. Wybierz **Powiększ pędzlem** i promień `6`. Zostaw włączone ograniczenie. Zacznij po stronie Sandomierza, tuż przy granicy, i przeciągnij kawałek. Puszczenie przycisku myszy kończy malowanie.
5. Cofnij pociągnięcie przez **Ctrl + Z** i sprawdź, czy wróciła poprzednia granica.

![Żółty fragment Krakowa po jednym pociągnięciu pędzlem.](screenshots/13-Brush.png)

**Brak pasków?** Jeśli pierwszy punkt leży w prowincji docelowej, ograniczenie może wykluczyć wszystkie zmiany. Anuluj podgląd i zacznij po drugiej stronie. Do przesuwania istniejącej krawędzi służą też [uchwyty granicy](README.md#przesuwanie-granicy).

## 6. Podział prowincji

Wydziel fikcyjną prowincję Highland z zachodniej części Tracji. To ćwiczenie dodaje nowe ID. Do korekty istniejącego podziału wystarczą narzędzia z ćwiczenia 5.

1. Wróć do **Wyglądu prowincji**, znajdź Trakiya (`460`) i wybierz **Mapa → + Prowincja**. Sprawdź nazwę wzorca.
2. Wpisz unikalny klucz, np. `PROV_Highland`. Kliknij **Utwórz i maluj**. Zapamiętaj przydzielony numer. W naszym przykładzie jest to `2020`.

![Okno nowej prowincji ze wzorcem Trakiya i kluczem PROV_Highland.](screenshots/14-New-ID.png)

3. Pozostaw zaznaczoną Highland. Wybierz **Wielokąt** i zaznacz **Tylko ID pod pierwszym punktem**. Zacznij wewnątrz zachodniej części Tracji. Kliknij przynajmniej trzy wierzchołki. Biały obrys może przecinać inne prowincje. Przeniesiesz tylko obszar w paski.
4. Zwróć uwagę na wyspę u dołu mapy. Ma to samo ID co Tracja, więc ograniczenie objęło również fragment wyspy.

![Pierwszy obrys z małym pasiastym fragmentem na wyspie.](screenshots/15-Island.png)

5. Przeciągnij dolny środkowy uchwyt w górę, aż paski znikną z wyspy. W przykładzie liczba pikseli spada z **5078 do 4975**. Naciśnij **Enter**.

![Poprawiony obrys z siedmioma punktami. Cała wyspa zostaje poza zaznaczeniem.](screenshots/15-Polygon.png)

**Sprawdź wynik.** Nowa prowincja powinna tworzyć jeden obszar, a wyspa pozostać przy Tracji. Anulowanie wielokąta pozostawia utworzoną definicję. Przed eksportem namaluj obszar lub cofnij utworzenie prowincji.

## 7. Obiekty

Nowa prowincja dziedziczy początkowe współrzędne wzorca. Rozstaw znaczniki przed zapisem.

1. Z zaznaczoną Highland wybierz **Wygląd prowincji → Rozmieść obiekty**.
2. Wybierz **Miasto** i kliknij wewnątrz granic. Włącz **Armia** i wskaż inne miejsce. Możesz też wpisać **X** i **Y**, a następnie nacisnąć **Ctrl + Enter**.
3. Rozmieść **Manufakturę** i **Środek**. Współrzędne w tabeli dotyczą dokładnie tego obrysu. W tym ćwiczeniu pomiń port.

| Znacznik | X | Y |
| --- | ---: | ---: |
| Miasto | 11032 | 2392 |
| Armia | 11074 | 2387 |
| Manufaktura | 11059 | 2408 |
| Środek | 11052 | 2398 |

![Znacznik armii wewnątrz Highland i jego współrzędne po prawej.](screenshots/16-Army.png)

**Sprawdź obie prowincje.** Wybieraj kolejno znaczniki i sprawdzaj ich położenie. Powtórz to dla Tracji. **Armia** ustawia pozycję znacznika na mapie. Skład i położenie oddziałów w scenariuszu sprawdzisz przez **Scenariusz → Struktura** w blokach `landunit`.

## 8. Właściciel i miasto

1. Wróć do **Scenariusza**, wyszukaj nowe ID i wybierz zakładkę **Prowincja**. W polach **Właściciel** i **Kontrola** wybierz `BYZ`. Naciśnij **Ctrl + Enter**. Osobno sprawdź pola **Narodowa** i **Roszczenia**.
2. Na warstwie **Właściciele** sprawdź, czy Highland i Tracja należą do jednego państwa. Sprawdź **Dochód** i **Rekrutów**. Kettler kopiuje wartości wzorca, więc pozostawienie obu pól na poziomie 12 zwiększy łączne zasoby kraju. Aby zachować poprzednią sumę, rozdziel każdą wartość między obie prowincje.

![Highland z właścicielem i kontrolą ustawionymi na BYZ.](screenshots/17-Ownership.png)

3. Otwórz **Miasto**. Przydzielenie właściciela utworzyło domyślne miasto. W polu **Nazwa** wpisz `Highland`, a w polu **Ludność** wpisz `2500`. Zatwierdź pola.

![Miasto Highland z 2500 mieszkańców.](screenshots/18-City.png)

4. Otwórz **Zmiany**. Zapisz kopię jako `HighlandLab`. Wczytaj jej scenariusz i znajdź Highland. Sprawdź ludność, kontrolę, teren, znaczniki i wyspę. W grze sprawdź również ustawienia wybrzeża, przeprawy i połączenia z sąsiadami.

**Błąd „Ponad 255 ID w regionie 2048 × 2048”** oznacza, że lokalna tablica jest pełna. Zmniejszenie obrysu może pomóc, jeśli ominiesz w ten sposób pełny region sąsiedni. Jeśli zabrakło miejsca w samym regionie, cofnij podział albo wybierz inną lokalizację. Ten limit zatrzymał naszą próbę w Sandomierzu. Przykład z Tracją przeszedł eksport i ponowny odczyt.

[Wróć do instrukcji](README.md) · [Zgłoś problem](https://github.com/Bezimienny111/MagellanFTG/issues)
