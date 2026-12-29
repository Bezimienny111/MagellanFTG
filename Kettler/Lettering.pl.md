# Jak zmienić nazwę prowincji na mapie

[English](Lettering.en.md) · **Polski** · [Instrukcja Kettlera 1.3](README.md)

W tym ćwiczeniu usuniesz napis **SURIYE**, odtworzysz cieniowanie i ułożysz nazwę **BASHAN** na łagodnym łuku. Przykład wykonano na prowincji **745** w Gloriana_WatK4. Jej granice, ID i nazwa w oknach gry pozostaną bez zmian.

| Przed zmianą | Po zmianie |
| --- | --- |
| ![Oryginalny napis SURIYE w Lewancie](screenshots/Lettering-PL-original.png) | ![Napis BASHAN na łuku po ukryciu uchwytów](screenshots/Lettering-PL-result.png) |

**Masz już edytowalny napis Kettlera?** Otwórz wyeksportowaną kopię z pasującym plikiem `.kettler` obok folderu moda. Przejdź do [kroku 3](#3-ułóż-nową-nazwę). Pędzel możesz też pominąć, gdy prowincja nie ma jeszcze napisu.

## 1. Znajdź prowincję

1. Rozpakuj cały ZIP. Uruchom **Kettler.exe** i otwórz plik `Map\id.tbl` swojego moda. Możesz również otworzyć scenariusz. Jeśli interfejs jest po angielsku, kliknij **PL**.
2. Wybierz **Mapa**, naciśnij **Ctrl + F**, wpisz `745` i kliknij **Znajdź**. Na innej mapie użyj nazwy lub ID swojej prowincji.
3. W trybie wyboru kliknij dwukrotnie prowincję i wybierz **Napis na mapie**. Sprawdź ID na pasku tytułu. W polu tekstowym zobaczysz nazwę pobraną z lokalizacji.

![Przycisk Napis na mapie w menu wyglądu prowincji](screenshots/Appearance-PL.png)

## 2. Usuń stare litery

Włącz **Pędzel do starego napisu**. Kettler ukryje proponowaną nazwę, żeby odsłonić oryginalną grafikę. Odznacz **Uchwyty, ikony i granica**, aby lepiej widzieć litery.

Dla SURIYE ustaw **Promień pędzla** na **12 px**. Przytrzymaj lewy przycisk myszy i przeciągnij po skosie od górnej krawędzi E do dołu S. Zamaluj również blade krawędzie liter. Pomarańczowy ślad pokazuje obszar do odtworzenia.

![Pomarańczowy ślad pędzla zakrywa sześć liter](screenshots/Lettering-PL-brush.png)

Puść przycisk. Kettler oszacuje cieniowanie na podstawie sąsiednich pikseli tej samej prowincji. Wąski pas przy granicy jest chroniony. Przy detalach terenu używaj mniejszego pędzla. **Cofnij ruch** cofa jedno pociągnięcie, a **Wyczyść maskę** wycofuje wszystkie ruchy pędzla w tym oknie.

![Odtworzone tło po zwolnieniu przycisku myszy](screenshots/Lettering-PL-repair.png)

Aby pozostawić puste miejsce, wybierz **Zastosuj tylko tło** i przejdź do kroku 4. Aby połączyć usunięcie starego napisu i dodanie nowego w jedną zmianę, **wyłącz pędzel** i przejdź dalej.

## 3. Ułóż nową nazwę

1. Wpisz `BASHAN`, wybierz **Times New Roman** i kliknij **Dopasuj**. Ponownie zaznacz **Uchwyty, ikony i granica**.
2. Na początek ustaw wysokość liter **10 px**, odstępy **3 px** i ton tuszu **63**. Napisy na mapie są składane wielkimi literami. Jeśli napis się nie mieści, wydłuż linię, zmniejsz odstępy lub wysokość liter.
3. Przeciągnij białe końce, aby ustawić kierunek i długość linii. Pociągnij złoty uchwyt lekko w dół, żeby wygiąć napis. Przycisk **Wyprostuj** usuwa krzywiznę.
4. Przeciągnij tło lewym przyciskiem, żeby przesunąć cały napis. Prawy przycisk przesuwa mapę, kółko zmienia powiększenie. Zostaw litery wewnątrz granicy i poza przerywanymi prostokątami ikon. Prostokąty mają orientacyjny rozmiar.

![Białe końce linii i złoty uchwyt łuku na napisie BASHAN](screenshots/Lettering-PL.png)

Ukryj uchwyty i sprawdź kolejno każdą warstwę **Lightmap** z listy. Dla każdej wybierz **Skala 1:1**. Jeśli nadal widać ślady liter, ponownie włącz pędzel i zakryj pozostałości. Kliknij **Zastosuj**. W głównym oknie **Ctrl + Z** cofnie naprawę tła i nowy napis razem.

## 4. Zapisz i otwórz kopię

Naciśnij **Ctrl + S**. W katalogu `Mods` podaj nową nazwę folderu, np. `Levant_Test`. Po eksporcie w edytorze nadal masz otwarty oryginał. Wybierz **Otwórz** i wskaż mapę lub scenariusz z **nowego** folderu, aby pracować dalej na kopii.

```text
Mods/
  Levant_Test/
  mod_Levant_Test.txt
  Levant_Test.kettler
```

Zachowaj te trzy elementy razem. Gra odczytuje napisy z tabel mapy. Plik obok folderu pozwala Kettlerowi zachować jeden edytowalny napis na prowincję oraz tło pod nim w każdej skali. Jeśli przenosisz folder lub zmieniasz jego nazwę, dopilnuj, aby plik `.kettler` miał zgodną nazwę i leżał obok. Zmiany warstw mapy w innych programach mogą spowodować utratę zgodności z tym plikiem.

Aby później usunąć własny napis, otwórz **Napis na mapie** i kliknij **Usuń napis Kettlera**. Odtworzone tło pozostanie. Jeśli nie widzisz przycisku, sprawdź, czy otwarto wyeksportowaną kopię i zachowano jej plik `.kettler`. Gdy go brakuje, widoczne litery można zamalować pędzlem.

Na koniec uruchom w FTG nowy scenariusz z wyeksportowanego moda. Sprawdź widok polityczny i ekonomiczny przy różnych powiększeniach. Jeśli chcesz też zmienić nazwę w podpowiedziach i oknach gry, osobno popraw odpowiedni wpis w plikach lokalizacji moda.
