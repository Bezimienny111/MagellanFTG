# Kettler 1.3 Preview

**Jak zmienić napis na mapie** · [English](Lettering.en.md) · [Polski poradnik](Lettering.pl.md)

**[Osiem ćwiczeń ze zrzutami ekranu](Tutorials.pl.md)** · [Kontrola i dyplomacja](Tutorials.pl.md#1-kontrola) · [Rysowanie i podział prowincji](Tutorials.pl.md#5-linia-i-pędzel)

Graficzny edytor modów For the Glory dla 64-bitowego Windows z .NET Framework 4.8. Oba moduły korzystają z jednej mapy, jednej historii zmian i jednego eksportu. Kettler używa bibliotek Magellan FTG i SharpZipLib.

Przycisk **EN** w prawym górnym rogu przełącza interfejs na angielski, a **PL** przywraca polski. Wybór jest zapisywany w pliku Kettler.lang obok programu. Wartości zapisane w modzie, nazwy własne i słowa kluczowe FTG zachowują oryginalną pisownię. [English guide](README.en.md)

## Pierwsze otwarcie

1. Rozpakuj cały ZIP. Zostaw trzy biblioteki DLL obok „Kettler.exe”.
2. Uruchom „Kettler.exe”. Wybierz w katalogu moda plik „Scenarios\1337 - Alternate Destinies.eeg” lub inny scenariusz .eeg albo .eug. Możesz również podać pełną ścieżkę jako pierwszy argument programu.
3. Do pracy z samą mapą wybierz „Map\id.tbl” danego moda. Moduł scenariusza będzie wtedy wyłączony. Ponownie otwórz plik scenariusza, aby pracować w obu modułach.
4. Wyszukaj prowincję po nazwie lub ID. Tag kraju, np. BYZ, prowadzi do stolicy. Lewy przycisk wybiera, prawy lub środkowy przesuwa mapę, kółko zmienia skalę. Kliknięcie minimapy przenosi widok.

Zrzuty pokazują angielską wersję Kettlera ze scenariuszem 1337. Wybierz **PL** w prawym górnym rogu, aby przełączyć interfejs na polski.

![Edytor scenariusza z zaznaczoną prowincją Byzantion. Po prawej widać właściciela, kontrolę i ustawienia prowincji.](screenshots/01-Scenario.png)

## Wygląd prowincji

Kliknij dwukrotnie prowincję w trybie wyboru lub użyj **Edytuj wygląd prowincji** pod jej nazwą. W module **Mapa** od razu zobaczysz te działania.

![Narzędzia wyglądu prowincji z opcją Napis na mapie.](screenshots/Appearance-PL.png)

- **Zmień kształt i granice** przybliża prowincję i oznacza uchwyty białymi punktami. Przeciągnij krawędź i zatwierdź podgląd.
- **Zmień rodzaj terenu** pokazuje typy gruntu dla lądu. Kliknięcie stosuje wybór i wpływa na warunki rozgrywki. Kolory służą do podglądu terenu.
- [**Napis na mapie**](#napis-na-mapie) pozwala odtworzyć tło po starym napisie i ułożyć nową nazwę na łuku.
- **Maluj cieniowanie** pozwala rozjaśniać lub przyciemniać oryginalną grafikę. Każde pociągnięcie zmienia jasność o wybraną siłę. Domyślnie pędzel działa wyłącznie w wybranej prowincji.
- **Rozmieść obiekty** pozwala wskazać ich pozycje kliknięciem.
- **Pozostałe dane prowincji** zawierają parametry geograficzne i gospodarcze.

Przycisk **‹ Wygląd prowincji** wraca do listy działań. **Esc** najpierw anuluje aktywny podgląd, potem cofa do menu. Pola formularza są stosowane przy zmianie zakładki. **Ctrl + Z** cofa zmianę. **Zapisz kopię** tworzy nowy mod. Edycja mapy wpływa na wszystkie scenariusze w tej kopii.

### Napis na mapie

Dwukrotnie kliknij prowincję i wybierz **Napis na mapie**. Kettler podpowie jej nazwę. Wpisany tekst zmienia wyłącznie grafikę mapy. Nazwę używaną w oknach gry zmieniaj osobno w lokalizacji.

1. Jeśli na mapie są już litery, włącz **Pędzel do starego napisu**. Pokryj litery wraz z wygładzonymi krawędziami. Po zwolnieniu przycisku Kettler oszacuje tło na podstawie sąsiednich pikseli tej prowincji. Przy granicach pozostawia pas ochronny. Sprawdź efekt na każdej warstwie. **Cofnij ruch** usuwa ostatnie pociągnięcie, a **Wyczyść maskę** cofa wszystkie pociągnięcia w oknie.
2. Wyłącz pędzel. Wpisz nową nazwę i wybierz **Dopasuj**. Skrajne punkty wyznaczają kierunek i długość linii, złoty uchwyt wygina łuk. Przeciągnij tło lewym przyciskiem, aby przenieść napis. Prawy przesuwa mapę, kółko zmienia powiększenie.
3. Ustaw krój, wysokość wersalików, odstępy i ton tuszu. Prostokąty wokół obiektów są orientacyjne. Sprawdź widok bez uchwytów i poszczególne warstwy w skali **1:1**. Jeśli litery wychodzą poza prowincję, przesuń je lub zmniejsz.
4. **Zastosuj** zapisuje naprawę i napis jako jedną zmianę. **Zastosuj tylko tło** pomija nowy tekst. Po zamknięciu okna użyj **Ctrl + Z**, aby cofnąć całą operację. **Ctrl + S** eksportuje kopię moda.

![Przykładowy napis BASHAN na miejscu oryginalnego SURIYE.](screenshots/Lettering-PL.png)

Każda prowincja może mieć jeden edytowalny napis. Obok wyeksportowanego folderu, np. `MojMod`, zachowaj plik `MojMod.kettler`. Zawiera ustawienia, maski i tło spod liter dla wszystkich skal. Po otwarciu kopii można przesunąć napis lub wybrać **Usuń napis Kettlera**. Odtworzone tło pozostaje. Gra korzysta z samych tabel mapy. Po utracie pliku lub zmianie tabel poza edytorem napis pozostanie widoczny, ale może wymagać ręcznego zamalowania. Po zmianie granic dopasuj napisy przed eksportem.

### Zmiana terenu

Po wybraniu **Zmień rodzaj terenu** kliknij typ terenu, aby od razu go zastosować. Znacznik przy **Forest** wskazuje, że teren Krakowa to las. Zmianę cofniesz skrótem **Ctrl + Z**.

![Panel typów terenu z zaznaczonym lasem i mapą okolic Krakowa.](screenshots/04-Terrain.png)

### Malowanie cieniowania

Wybierz **Maluj cieniowanie**, ustaw promień i siłę pędzla, a następnie przeciągnij po mapie. Pozostaw zaznaczoną opcję **Selected province only**, aby chronić sąsiednie prowincje.

![Rozjaśnianie mapy z pędzlem ograniczonym do obszaru Krakowa.](screenshots/05-Shading.png)

## Scenariusz

Panel ma trzy zakładki. **Prowincja** zawiera przynależność i nadpisania, **Miasto** obejmuje ludność i zabudowę, a **Źródła** wskazują dokumenty i jednostki. Zmiana zakładki stosuje wpisane wartości.

![Zakładka Miasto z nazwą Konstantinoupolis, liczbą ludności, poziomem fortu i budynkami.](screenshots/02-City.png)

Właściciel i kontrolujący to osobne pola. Własność przenosi blok miasta, a wojska zachowują przynależność do swojego kraju. W polach „Narodowa” i „Roszczenia” wpisuj tagi oddzielone spacjami. Przed przeniesieniem stolicy ustaw „Stolica” na „yes” w innym mieście dotychczasowego właściciela.

Ustaw ludność, poziom fortu od 0 do 6, budynki i manufakturę. Przypisanie niezamieszkanej prowincji tworzy miasto z domyślną populacją 1000. Ustaw własną liczbę, jeśli potrzeba. Pochodzenie nadpisań sprawdzisz w zakładce Źródła. Wyczyszczenie nadpisania przywraca wartość z bazy mapy.

- **Kraje** otwiera ustawienia skarbu, inflacji, religii, kolonistów i AI.
- **Struktura** pokazuje hierarchię dokumentów. Rozwiń kraj, a następnie wybierz np. landunit, navalunit, diplomacy, technology lub city. Zmieniaj pola w tabeli. W części globaldata znajdziesz daty i wojny. Przycisk „+ Blok” przyjmuje pojedynczy blok w składni FTG.
- **Źródła** pozwalają edytować tekst dokumentu. Lista include i numery ID bazy prowincji pozostają stałe podczas edycji tekstowej. Pola zaawansowane wymagają znajomości składni i reguł FTG.

## Przesuwanie granicy

1. Otwórz **Mapa → Zmień kształt i granice**. Przybliż widok kółkiem. Zasięg w pikselach określa długość odcinka po każdej stronie miejsca kliknięcia.
2. Przeciągnij krawędź między sąsiadami. Program automatycznie rozpoznaje oba ID. Białe uchwyty pozwalają dopracować kształt. Szare końce pozostają nieruchome.
3. Przerywana linia pokazuje dotychczasową granicę. Paski oznaczają piksele, które zmienią przynależność. Sprawdź oba ID i liczbę zmienianych pikseli.

   ![Podgląd przesunięcia granicy między Sandomierzem a Krakowem. Paski wskazują 382 piksele objęte zmianą.](screenshots/06-Border-preview.png)

4. **Enter** stosuje podgląd, **Esc** go odrzuca. **Ctrl + Z** cofa całe zatwierdzone przesunięcie. Narzędzie obsługuje wspólną krawędź dwóch prowincji, w tym lądu i morza. Nie przesuwa krawędzi stykającej się z niezdefiniowanym obszarem.

## Rysowanie i podział

W trybie **Mapa** wybierz docelową prowincję lub użyj **+ Prowincja**. Nowe ID dziedziczy wybrane parametry wzorca. Nadaj unikalny klucz, np. PROV_Nowa_Wyspa. W panelu **Kształt i granice** wybierz narzędzie.

| Skrót | Narzędzie | Działanie |
| --- | --- | --- |
| G | Przesuń granicę | Dopasuj istniejący odcinek za pomocą uchwytów. |
| B | Powiększ pędzlem | Przeciągnij, aby malować bezpośrednio. Jeden ruch to jeden krok historii. |
| L | Linia | Kliknij co najmniej dwa punkty. Powstanie pas wybranej szerokości z docelowym ID. |
| P | Wielokąt | Kliknij co najmniej trzy punkty. Wnętrze zostanie przypisane do docelowego ID. |

Skróty działają, gdy mapa ma fokus. Ctrl + klik pobiera docelowe ID przed rozpoczęciem rysunku. **Tylko ID pod pierwszym punktem** chroni pozostałe prowincje. Przy dzieleniu prowincji wybierz nowe ID jako docelowe, włącz maskę i umieść pierwszy punkt na dzielonym obszarze.

Dla linii i wielokąta przeciągaj punkty, używaj Shift + klik do wstawienia punktu na najbliższym odcinku i Alt + klik do usunięcia punktu. Backspace usuwa ostatni punkt. Enter zatwierdza pełny podgląd, Esc go anuluje. Duże kształty rysuj partiami. Klawisze [ i ] zmieniają rozmiar. Promień 0 maluje pojedynczy piksel. Można wybrać pędzel okrągły lub kwadratowy.

**Stały ton** ustawia jasność 0–63 w oryginalnej grafice. Napisy i obrysy zapisane w cieniowaniu wymagają ręcznej korekty. **Rozmieść obiekty** pozwala ustawić miasto, armię, port, manufakturę i środek. Po podziale popraw też pozycje w starej prowincji. Dla wybrzeża sprawdź typ oraz ID morza. W scenariuszu przydziel nowej prowincji właściciela, kontrolę i dane miasta.

## Zapis i kontrola

Jeśli ostatnia dodana prowincja wyświetla się w grze jako **Terra Incognita**, otwórz w Kettlerze plik **Map\id.tbl** ze starszego eksportu. Wybierz **Zapisz kopię** (Ctrl + S) i podaj nową nazwę moda. Uruchom nowy scenariusz z tej kopii. Jeśli masz wersję sprzed namalowania dodatkowej prowincji testowej, użyj jej. Eksport zachowuje wszystkie namalowane prowincje.

Gdy najwyższe ID ma piksele na mapie, eksport mapy rezerwuje kolejne ID w bazie bez przypisywania mu pikseli. Przy następnym podziale Kettler wykorzysta ten numer i przesunie rezerwę o jedno miejsce. Najwyższe ID nowej grywalnej prowincji to 9998. Eksport samego scenariusza nie naprawia starszej mapy.

- Ctrl + Enter zatwierdza formularz. Zmiana wyboru również zatwierdza wpisy. Ctrl + Z cofa, Ctrl + Y ponawia. Każdy ruch pędzla to jeden krok.
- „Zmiany” pokazują historię, ostrzeżenia i różnice w dokumentach. Ctrl + S tworzy nowy folder i deskryptor mod_Nazwa.txt. Wskaż nową nazwę w katalogu Mods, używając liter ASCII, cyfr, łącznika lub podkreślenia.
- Źródłowy mod pozostaje otwarty. Każdy kolejny eksport wymaga nowej nazwy. Aby kontynuować później, otwórz scenariusz wyeksportowanej kopii. Historia działa do zamknięcia projektu.
- Eksport pomija repozytorium, katalog roboczy, zapisy gry, logi i zrzuty ekranu. Po błędzie lub przerwaniu kopiowania może pozostać tymczasowy katalog .kettler-… w katalogu docelowym.
- Edycja wyłącznie scenariusza pozostawia tabele mapy bez zmian. Edycja geometrii przelicza bezpośrednie styki, obwiednie, lokalne ID i odkrywanie w pobliżu zmian. Sprawdź ręcznie szczególne połączenia, rzeki, cieśniny i pozycje obiektów. Edytor nie symuluje silnika gry.

## Zakres wersji

Przetestowano lokalne mody Gloriana_WatK4 i Gloriana_1337. Obsługiwany jest natywny format FTG z Db\Map\provinces.txt i mapą 18944 × 7296. Wymagane są standardowe tabele i pierwsze trzy lightmapy. Czwarta i piąta są aktualizowane, gdy występują w modzie. Kettler korzysta z angielskiej lokalizacji nazw. Limit to 10000 miejsc na ID i 255 lokalnych ID na region. Przed rozpoczęciem kampanii sprawdź kopię w grze, również po zapisie i wznowieniu rozgrywki.

## Kompilacja w repozytorium

W katalogu Kettler uruchom w PowerShell „.\build.ps1 -Rebuild -Package”. Przełącznik „-Test” wykonuje testy na lokalnych modach ze ścieżki określonej w skrypcie i tworzy kopie w artifacts\kettler-tests. Program korzysta z systemowego kompilatora .NET Framework. Źródła i pochodzenie bibliotek opisuje główny README projektu Magellan FTG.
