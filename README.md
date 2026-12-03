# Klient Unity

Projekt Unity 6 (6000.6.7f1) gry „Łąka Kwietna”. Jest budowany jako WebGL. Serwer udostępnia pliki gry pod swoim adresem, a gra łączy się z serwerem, z którego wczytała stronę. Uruchomienie serwera i grę w sieci lokalnej opisuje [README w katalogu głównym](../README.md).

## Budowanie

1. `dotnet build` w katalogu głównym kopiuje `LakaKwietna.Core.dll` i `LakaKwietna.Contracts.dll` do `Assets/Plugins/LakaKwietna/`. Trzeba go uruchomić przed pierwszym otwarciem projektu i po każdej zmianie w `src/LakaKwietna.Core`. Jeśli edytor trzyma plik, zamknij Unity i zbuduj jeszcze raz.
2. W Unity Hub: *Add → Add project from disk*, katalog `client/`.
3. Menu *Łąka Kwietna → Zbuduj grę (WebGL)*. Można też z linii poleceń, przy zamkniętym edytorze (kilka minut):

   ```powershell
   & 'D:\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe' -batchmode -quit -projectPath client -buildTarget WebGL `
     -executeMethod LakaKwietna.Client.EditorTools.WebGlBuild.BuildGame -logFile unity-build.log
   ```

Build trafia do `src/LakaKwietna.Server/wwwroot` (katalog jest w `.gitignore`).

W trybie *Play* w edytorze gra nie połączy się z serwerem, bo połączenie idzie przez JavaScript przeglądarki.

## Rozgrywka

- **Menu i lobby.** Gracz podaje nazwę, tworzy grę dla 2–5 osób albo dołącza kodem. W lobby można skopiować kod albo link z wpisanym kodem. Gospodarz rozpoczyna grę.
- **Tura.** Gracz może najpierw wymienić pole sklepu, oddając wolnego owada. Potem bierze kafelek ze sklepu i kładzie go na podświetlonym polu łąki. Może też zwabić owady w zielonej obwódce i zapylić jeden kwiat. *Zatwierdź turę* wysyła ruch do serwera, a *Cofnij* go cofa. Jeśli serwer odrzuci turę, ruch zostaje na ekranie razem z opisem błędu.
- **Widok.** Lewy przycisk myszy wykonuje akcję, prawy lub środkowy przesuwa łąkę, a kółko ją przybliża. Kliknięcie gracza na liście pokazuje jego łąkę. Cele osobiste wszystkich graczy są jawne.
- **Wyniki.** Ekran wyników pokazuje ranking z podziałem punktów i końcową łąkę wybranego gracza.
- **Zerwane połączenie.** Token gracza jest zapisany w karcie przeglądarki. Gra co 2 sekundy próbuje wrócić do partii, a po odświeżeniu strony wraca sama.

Czcionka WebGL nie ma półpauzy ani wielokropka, dlatego teksty używają łącznika i trzech kropek.

## Sceny pomocnicze

| Scena | Do czego służy |
|---|---|
| `Plansza` | Tura na łące i sklepie bez serwera, w trybie *Play*, z tymi samymi regułami co serwer. Z menu *Łąka Kwietna* można odtworzyć scenę i zapisać podgląd planszy do PNG. |
| `TestPolaczenia` | Sprawdza połączenie WebGL z serwerem. Dwóch graczy na jednej stronie tworzy grę, dołącza, startuje i rozgrywa turę, a wynik każdego kroku widać na ekranie i w konsoli przeglądarki. Build: *Łąka Kwietna → Zbuduj test połączenia (WebGL)*. |

## Kod

| Miejsce | Zawartość |
|---|---|
| `Assets/Scripts/Game/` | Gra: ekrany w IMGUI (`GameApp`), wygląd interfejsu (`Ui`), połączenie i kopia stanu (`GameClient`), plan tury sprawdzany regułami z Core (`TurnPlanner`), dostęp do przeglądarki (`BrowserTools`) |
| `Assets/Scripts/Board/` | Rysowanie łąki i sklepu (`MeadowView`, `ShopView`), układ heksów, kolory, sprite'y i scena `Plansza` (`BoardSandbox`) |
| `Assets/Scripts/Network/` | Hub SignalR przez wtyczkę JavaScript (`HubBridge`, `GameConnection`), JSON (`HubJson`), test połączenia |
| `Assets/Plugins/WebGL/` | Wtyczki `.jslib`: klient `@microsoft/signalr`, `sessionStorage` i schowek |
| `Assets/WebGLTemplates/LakaKwietna/` | Strona gry i `signalr.min.js` 9.0.19 (licencja MIT) |
| `Assets/Editor/` | Polecenia menu *Łąka Kwietna*: tworzenie scen i build WebGL |
| `Assets/Resources/Insects/`, `ArtSource/Insects/` | Ikony owadów (PNG) i ich źródła SVG z frontendu prototypu |
| `Assets/link.xml` | Chroni biblioteki Core i Contracts przed usunięciem kodu przy buildzie |

