# Klient Unity

Projekt Unity 6 (6000.6.7f1) gry „Łąka Kwietna”, budowany jako WebGL. Jak zbudować i uruchomić całą grę, opisuje [README w katalogu głównym](../README.md).

## Ważne przy pracy z projektem

- Przed otwarciem projektu trzeba uruchomić `dotnet build` w katalogu głównym repozytorium. Kopiuje ono biblioteki `LakaKwietna.Core.dll` i `LakaKwietna.Contracts.dll` do `Assets/Plugins/LakaKwietna`. Po zmianach w `src/LakaKwietna.Core` trzeba je uruchomić jeszcze raz.
- W trybie *Play* w edytorze gra nie połączy się z serwerem, bo połączenie idzie przez JavaScript przeglądarki. Grę sprawdza się po zbudowaniu, w przeglądarce.
- Grę można też zbudować z linii poleceń, przy zamkniętym edytorze (ścieżkę do Unity trzeba dopasować):

  ```powershell
  & 'C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe' -batchmode -quit -projectPath client -buildTarget WebGL -executeMethod LakaKwietna.Client.EditorTools.WebGlBuild.BuildGame -logFile unity-build.log
  ```

## Sceny

| Scena | Do czego służy |
|---|---|
| `Gra` | Cała gra: menu, lobby, rozgrywka i wyniki |
| `Plansza` | Układanie kafelków i owadów bez serwera, w trybie *Play* w edytorze |
| `TestPolaczenia` | Sprawdzenie połączenia z serwerem; build z menu *Łąka Kwietna → Zbuduj test połączenia (WebGL)* |

## Kod

| Katalog | Zawartość |
|---|---|
| `Assets/Scripts/Game` | Ekrany gry, połączenie z serwerem, plan tury |
| `Assets/Scripts/Board` | Rysowanie łąki i sklepu, scena `Plansza` |
| `Assets/Scripts/Network` | Połączenie z hubem SignalR przez JavaScript, test połączenia |
| `Assets/Plugins/WebGL` | Wtyczki JavaScript: klient SignalR, pamięć karty i schowek |
| `Assets/WebGLTemplates/LakaKwietna` | Strona HTML gry i biblioteka `@microsoft/signalr` |
| `Assets/Editor` | Polecenia menu *Łąka Kwietna*: tworzenie scen i build WebGL |

Dokładny opis kodu jest w [docs/09-przewodnik-po-kodzie.md](../docs/09-przewodnik-po-kodzie.md), w rozdziale 11.
