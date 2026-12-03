# Klient Unity

Projekt Unity 6 (6000.6.7f1) gry „Łąka Kwietna”. Jest budowany jako WebGL i działa w przeglądarce, a serwer gry udostępnia jego pliki pod swoim adresem.

## Jak zagrać

Potrzebne są .NET SDK 9 (albo nowszy) i Unity 6000.6.7f1 z modułem *Web Build Support*.

1. Zbuduj biblioteki wspólne (kopiują się do Unity):

   ```bash
   dotnet build
   ```

2. Zbuduj grę jako WebGL. W edytorze: menu *Łąka Kwietna → Zbuduj grę (WebGL)*. Z linii poleceń, przy zamkniętym edytorze (ok. 3–4 minuty):

   ```powershell
   & 'F:\Unity\Editor\6000.6.7f1\Editor\Unity.exe' -batchmode -quit -projectPath client -buildTarget WebGL `
     -executeMethod LakaKwietna.Client.EditorTools.WebGlBuild.BuildGame -logFile unity-build.log
   ```

   Build trafia do `src/LakaKwietna.Server/wwwroot` (katalog jest w `.gitignore`). Scena `Assets/Scenes/Gra.unity` powstaje sama, jeśli jej nie ma.

3. Uruchom serwer:

   ```bash
   dotnet run --project src/LakaKwietna.Server --urls http://localhost:5299
   ```

4. Otwórz `http://localhost:5299` w przeglądarce. Wpisz nazwę, wybierz liczbę graczy i kliknij *Utwórz grę*. Pozostali gracze otwierają ten sam adres, wpisują kod gry i klikają *Dołącz*, albo otwierają link z przycisku *Kopiuj link do gry* (kod jest wtedy wpisany). Gospodarz klika *Rozpocznij grę*.

Każda karta przeglądarki to osobny gracz, więc do próby wystarczą dwie karty. Grę w kilka osób na różnych komputerach umożliwia sieć lokalna (README w katalogu głównym, „Gra w sieci lokalnej”), tunel albo serwer w internecie. Talia 14 przykładowych celów osobistych wystarcza na partię 2–5 graczy.

### Ekrany gry

| Ekran | Co można zrobić |
|---|---|
| Menu | Nazwa gracza (zapamiętana w przeglądarce), utworzenie gry dla 2–5 graczy, dołączenie kodem. Na dole adres serwera. |
| Lobby | Kod gry do podyktowania, kopiowanie kodu albo linku, lista graczy z kropką połączenia i oznaczeniem gospodarza, wolne miejsca. Gospodarz rozpoczyna grę od 2 graczy. *Opuść* wraca do menu. |
| Rozgrywka | Pasek: runda, czyja tura, stan połączenia. Po lewej gracze z punktami (karty celów, cele osobiste i zapylenia) i karty celów z punktami oglądanej łąki; kliknięcie karty pokazuje jej opis i tabelę punktów. Na środku łąka, pod nią pasek z komunikatem o niedozwolonym ruchu (inne podpowiedzi nie są wyświetlane), po prawej sklep, cele osobiste oglądanego gracza z bieżącym wynikiem (cele są jawne) i przyciski tury. Z wybranego owada rezygnuje się, klikając go w sklepie jeszcze raz. |
| Wyniki | Zwycięzca albo remis, ranking z podziałem na zapylenia, karty i cele osobiste, punkty za każdą kartę i cele osobiste wybranego gracza, jego końcowa łąka. *Wróć do menu* kończy udział w grze. |

### Tura

1. Na początku tury możesz wymienić pole sklepu (R13): *Wymień pole sklepu*, potem pole w sklepie, potem wolnego owada na łące (podświetlonego). Owad wraca do zapasu, a pole dostaje nowy kafelek i owady. Wymian może być kilka.
2. Kliknij kafelek w sklepie, a potem podświetlone pole łąki. Gdy na polu stoi owad, kliknij jeszcze puste pole obok, na które go przestawić (R18).
3. Owady w zielonej obwódce możesz zwabić: kliknij owada w sklepie, a potem podświetlone pole na łące. Kwiat z zieloną obwódką można zapylić (najwyżej jeden w turze). Owada można też odrzucić (*Odrzuć*).
4. *Zatwierdź turę* wysyła całą turę do serwera. *Cofnij* cofa ruchy tury (bez wymian pola, które serwer już wykonał). Jeśli serwer odrzuci turę, plan zostaje z opisem błędu.

W cudzej turze możesz kliknąć gracza na liście, żeby zobaczyć jego łąkę razem z niezatwierdzonymi ruchami. Na początku twojej tury widok wraca na twoją łąkę.

Mysz: lewy przycisk – akcja, prawy lub środkowy – przesuwanie łąki, kółko – przybliżenie. Przyciski *-*, *+* i *Cała* w rogu łąki zmieniają przybliżenie i pokazują całą łąkę.

### Zerwane połączenie

Token gracza jest zapisany w karcie przeglądarki (sessionStorage). Po zerwaniu połączenia gra co 2 sekundy próbuje wrócić, a po odświeżeniu strony wraca sama. Jeśli gry już nie ma (np. po restarcie serwera), gracz trafia do menu z komunikatem. Gracz, który zamknie kartę, zostaje w partii jako rozłączony i może wrócić z tej samej karty.

### Uwagi

- Czcionka interfejsu w WebGL nie ma niektórych znaków (np. półpauzy i wielokropka), dlatego teksty używają zwykłego łącznika i trzech kropek.
- W edytorze (tryb *Play*) gra się nie połączy, bo połączenie idzie przez JavaScript przeglądarki. Do sprawdzania reguł bez serwera służy scena `Plansza`.

## Pierwsze uruchomienie

1. Zbuduj biblioteki wspólne. `dotnet build` kopiuje `LakaKwietna.Core.dll` i `LakaKwietna.Contracts.dll` do `Assets/Plugins/LakaKwietna/` (katalog jest w `.gitignore`):

   ```bash
   dotnet build D:/planszowka/LakaKwietna
   ```

2. W Unity Hub wybierz *Add → Add project from disk* i wskaż katalog `client/`.
3. Otwórz scenę `Assets/Scenes/Plansza.unity` i naciśnij *Play*.

Po zmianie kodu w `src/LakaKwietna.Core` wystarczy ponownie uruchomić `dotnet build`; Unity samo przeładuje bibliotekę. Jeśli kopiowanie się nie uda, bo edytor trzyma plik, kompilacja pokaże ostrzeżenie; wtedy zamknij Unity i zbuduj jeszcze raz.

## Scena planszy

Scena `Plansza` służy do ręcznego testowania łąki i sklepu bez serwera. Ruchy przechodzą przez reguły z `LakaKwietna.Core`, tak samo jak później na serwerze.

| Element | Działanie |
|---|---|
| *Sklep* | Tura jak w grze. Kliknij kafelek w sklepie (prawy górny róg), potem podświetlone pole na łące; gdy na polu stoi owad, kliknij jeszcze puste pole obok, na które go przestawić (R18). Następnie możesz zwabić owady spod tego kafelka: owad w zielonej obwódce kliknij w sklepie, a potem pole na łące (najwyżej jedno zapylenie). Każdy aktywny symbol to punkt na owada tego rodzaju, a zwabiony owad zużywa tyle punktów, ile kosztuje: przy jednym symbolu pszczoły weźmiesz jedną pszczołę za 1, a druga zrobi się szara. Panel pokazuje, ile punktów zostało. Owady wyszarzone są za drogie. Przyciski: *Odrzuć owada*, *Zakończ turę* (pole sklepu uzupełnia się z puli), *Cofnij turę* (łąka i sklep wracają do stanu z początku tury). |
| Sklep | Trzy kafelki oferty, pod każdym trzy owady. Owad uniesiony wyżej kosztuje 2 punkty (aktywne symbole jego rodzaju), pozostałe po 1 (R7, R21). Sklep jest przypięty do kamery, więc przy przesuwaniu i przybliżaniu łąki zostaje w rogu. Pula ma stałe ziarno, więc po wczytaniu łąki sklep wygląda zawsze tak samo. |
| *Owad* | Wybierz owada i kliknij pole. Zielona obwódka oznacza kwiat, który ten owad może zapylić; półprzezroczyste pola to puste miejsca obok kwiatów. |
| *Usuń wolnego owada* | Usuwa owada stojącego poza kwiatem, tak jak przy wymianie pola sklepu (R13). |
| Komunikat | Wynik ruchu albo numer naruszonej reguły z opisem. |
| Mysz | Czerwona obwódka pokazuje pole pod kursorem, którego dotyczy kliknięcie. Lewy przycisk: akcja. Prawy lub środkowy: przesuwanie widoku. Kółko: przybliżenie. |

Owady są pokazane czarną ikoną na mniejszym heksie w kolorze owada: pszczoła żółtym, żuk zielonym, motyl różowym. Owad stojący na polu ma heks w pełnym kolorze. Kwiat bez owada pokazuje ikonę owada, który może na nim usiąść (symbol wabienia), na heksie w wybielonym kolorze tego kwiatu.

Menu *Łąka Kwietna* w edytorze ma dwa polecenia: *Utwórz scenę planszy* (odtwarza scenę) i *Zapisz podgląd planszy do PNG* (obraz przykładowej łąki i sklepu w trakcie tury, np. do dokumentacji).

## Test połączenia z serwerem (WebGL)

Scena `TestPolaczenia` sprawdza, czy gra zbudowana jako WebGL rozmawia z serwerem. Na jednej stronie działa dwóch graczy z osobnymi połączeniami: Ania tworzy grę, Łucja Żółć dołącza kodem, gra startuje i jeden gracz rozgrywa turę. Każdy krok pojawia się na ekranie i w konsoli przeglądarki (wiersze `[Test połączenia]`) jako *OK* albo *BŁĄD*, razem z czasami odpowiedzi serwera. Test sprawdza:

- połączenie z hubem `/hubs/game` przez klienta SignalR dla JavaScriptu;
- metody `CreateGame`, `JoinGame`, `StartGame`, `SubmitTurn` i `GetSnapshot` oraz zdarzenia `LobbyUpdated`, `GameStarted` i `TurnCompleted`;
- odczyt JSON z serwera (Newtonsoft.Json) i polskie znaki w nazwie gracza;
- sumę SHA-256 stanu policzoną w przeglądarce, zarówno po starcie, jak i po zastosowaniu tury (`StateHasher`, `StateUpdates`);
- odrzucenie tury gracza, który nie ma ruchu (`not_your_turn`).

Do budowania potrzebny jest moduł *Web Build Support* w Unity 6000.6.7f1.

1. Zbuduj biblioteki wspólne (`dotnet build`, jak wyżej).
2. Zbuduj test. Możesz to zrobić w edytorze przez menu *Łąka Kwietna → Zbuduj test połączenia (WebGL)* albo z linii poleceń, przy zamkniętym edytorze:

   ```powershell
   & 'F:\Unity\Editor\6000.6.7f1\Editor\Unity.exe' -batchmode -quit -projectPath client -buildTarget WebGL `
     -executeMethod LakaKwietna.Client.EditorTools.WebGlBuild.BuildConnectionTest -logFile unity-build.log
   ```

   Build trafia do `src/LakaKwietna.Server/wwwroot` (katalog jest w `.gitignore`). Opcją `-buildPath` możesz wskazać inny katalog. Scena `Assets/Scenes/TestPolaczenia.unity` powstaje sama, jeśli jej nie ma. Możesz ją też odtworzyć poleceniem *Łąka Kwietna → Utwórz scenę testu połączenia*.
3. Uruchom serwer i otwórz w przeglądarce adres podany w poleceniu, tutaj `http://localhost:5299`:

   ```bash
   dotnet run --project src/LakaKwietna.Server --urls http://localhost:5299
   ```

Gra łączy się z serwerem, z którego wczytano stronę. Jeśli strona pochodzi z innego miejsca, np. z *Build And Run* w Unity, podaj adres serwera w adresie strony, np. `?server=http://localhost:5299`. W trybie deweloperskim serwer przyjmuje połączenia z każdej strony na `localhost` (CORS).

W edytorze (tryb *Play*) test się nie uruchamia, bo połączenie idzie przez JavaScript przeglądarki.

## Kod

| Plik | Odpowiedzialność |
|---|---|
| `Assets/Scripts/Game/GameApp.cs` | Gra (scena `Gra`): ekrany menu, lobby, rozgrywki i wyników w IMGUI, łąka i sklep, mysz i kamera, akcje wysyłane do serwera |
| `Assets/Scripts/Game/GameClient.cs` | Połączenie z serwerem, kod i token gracza, kopia stanu gry uaktualniana zdarzeniami (`StateUpdates`), powrót po zerwaniu połączenia |
| `Assets/Scripts/Game/TurnPlanner.cs` | Plan tury na łące i sklepie odtworzonych ze stanu serwera (`CoreMapper`), sprawdzany przez `TurnRules`; wymiana pola sklepu (R13) |
| `Assets/Scripts/Game/Ui.cs` | Wygląd interfejsu według makiet: kolory, zaokrąglone panele i przyciski, heksy kart celów i kształty celów osobistych |
| `Assets/Scripts/Game/BrowserTools.cs` | Adres serwera i parametry z adresu strony, pamięć karty przeglądarki (sessionStorage) i schowek |
| `Assets/Plugins/WebGL/BrowserTools.jslib` | Wtyczka JavaScript do `BrowserTools`: `sessionStorage` i `navigator.clipboard` |
| `Assets/Scripts/Board/HexLayout.cs` | Zamiana współrzędnych pola (q, r) na pozycję na ekranie i z powrotem |
| `Assets/Scripts/Board/HexSprites.cs` | Sprite'y planszy: heks, obwódka i kwadrat (tło sklepu) rysowane w kodzie oraz ikony owadów wczytywane z `Assets/Resources/Insects` |
| `Assets/Scripts/Board/BoardPalette.cs` | Kolory i polskie nazwy elementów, zgodne z `data/content/elements.json`; wybielone kolory kwiatów pod symbolami wabienia |
| `Assets/Scripts/Board/MeadowView.cs` | Widok łąki: rysuje obiekt `Meadow` z Core, żetony owadów i symbole wabienia oraz podświetla dozwolone pola |
| `Assets/Scripts/Board/ShopView.cs` | Widok sklepu: kafelki oferty i owady pod nimi (droższy owad wyżej), wyróżnienia w trakcie tury, rozpoznawanie kliknięć; w grze wpasowany w panel interfejsu (`FitTo`) |
| `Assets/Scripts/Board/BoardSandbox.cs` | Scena testowa: tura ze sklepem jako `TurnPlan` sprawdzany przez `TurnRules`, panel z wyborem trybu, obsługa myszy, komunikaty o regułach |
| `Assets/Scripts/Network/HubBridge.cs` | Jedno połączenie z hubem przez wtyczkę `.jslib`: start, wywołania metod i zdarzenia jako tekst JSON, odpowiedzi z JavaScriptu przez funkcję zwrotną |
| `Assets/Scripts/Network/GameConnection.cs` | Połączenie gry z serwerem: metody huba przez interfejs `IGameHub`, zdarzenia do odbiorcy `IGameClient`, zamiana JSON na obiekty DTO |
| `Assets/Scripts/Network/HubJson.cs` | Ustawienia Newtonsoft.Json zgodne z serwerem: nazwy pól i wartości wyliczeń w camelCase |
| `Assets/Scripts/Network/ConnectionTest.cs` | Scena testu połączenia: dwóch graczy, kolejne kroki z wynikiem i czasem na ekranie i w konsoli |
| `Assets/Plugins/WebGL/SignalRBridge.jslib` | Wtyczka JavaScript: tworzy połączenia klienta `@microsoft/signalr` i przekazuje komunikaty między nimi a C# |
| `Assets/WebGLTemplates/LakaKwietna/` | Szablon strony gry: `index.html` (gra na całe okno, postęp wczytywania) i `signalr.min.js` (`@microsoft/signalr` 9.0.19, licencja MIT w `signalr.LICENSE.txt`) |
| `Assets/link.xml` | Chroni `LakaKwietna.Contracts` i `LakaKwietna.Core` przed usunięciem kodu przy buildzie (Newtonsoft.Json używa ich przez refleksję) |
| `Assets/Editor/BoardSceneSetup.cs` | Polecenia edytora z menu *Łąka Kwietna*: scena planszy i podgląd PNG |
| `Assets/Editor/WebGlBuild.cs` | Polecenia edytora: scena gry i scena testu połączenia oraz ich build WebGL do katalogu serwera |
| `Assets/Resources/Insects/*.png` | Ikony owadów 256×256, czarne na przezroczystym tle |
| `ArtSource/Insects/*.svg` | Źródła ikon: pliki z frontendu prototypu, przerobione na czarne i z marginesem; białe nacięcia żuka są maską, więc w PNG są przezroczyste |

### Ikony owadów

Pliki PNG powstały z plików SVG w `ArtSource/Insects` przez zrzut ekranu w Edge bez okna, z przezroczystym tłem. Aby wygenerować je ponownie, np. po zmianie SVG, uruchom w PowerShellu z katalogu `client`:

```powershell
$edge = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
foreach ($n in 'bee','beetle','butterfly') {
  Start-Process $edge -Wait -NoNewWindow -ArgumentList '--headless=new', '--disable-gpu', '--hide-scrollbars',
    "--user-data-dir=$env:TEMP\edge-icons", '--default-background-color=00000000', '--window-size=256,256',
    "--screenshot=$PWD\Assets\Resources\Insects\$n.png", "file:///$($PWD -replace '\\','/')/ArtSource/Insects/$n.svg"
}
```

Unity importuje je jako zwykłe tekstury; `HexSprites.InsectIcon` tworzy z nich sprite'y w kodzie, więc ustawień importu nie trzeba zmieniać.

## Dalsze kroki

- Prawdziwe karty celów osobistych w `data/content/personal-goals.json` zamiast 14 przykładowych (7 mniejszych i 7 większych; ta liczba wystarcza już na partię 5 osób).
- Test ze znajomymi przez tunel i testy w Chrome, Edge i Firefox (tygodnie 7–8).
