# Łąka Kwietna

Sieciowa wersja gry planszowej „Łąka Kwietna” dla 2–5 graczy: gra w przeglądarce (Unity WebGL) i autorytatywny serwer ASP.NET Core SignalR, który trzyma stan partii w pamięci. Projekt realizowany w ramach pracy inżynierskiej.

## Struktura

| Katalog | Zawartość |
|---|---|
| `data/content/` | Zawartość gry w JSON: parametry, kafelki, karty celów, cele osobiste |
| `src/LakaKwietna.Core/` | Wspólna biblioteka reguł gry (netstandard2.1, C# 9), używana przez serwer i klienta Unity |
| `src/LakaKwietna.Contracts/` | Kontrakt komunikacji: interfejsy huba SignalR i DTO |
| `src/LakaKwietna.Server/` | Serwer autorytatywny ASP.NET Core (.NET 9): hub SignalR, sesje i lobby, limity partii |
| `tests/LakaKwietna.Tests/` | Testy xUnit: jednostkowe i integracyjne (serwer w pamięci, klient SignalR) |
| `client/` | Projekt Unity 6 budowany jako WebGL: cała gra w przeglądarce (menu, lobby, rozgrywka, wyniki), scena testowa `Plansza` i test połączenia z serwerem `TestPolaczenia` |

## Wymagania

- .NET SDK 9
- Unity 6000.6.7f1 z modułem Web Build Support (do klienta)

## Jak uruchomić grę

1. Zbuduj biblioteki wspólne i uruchom testy. `dotnet build` kopiuje też biblioteki `LakaKwietna.Core.dll` i `LakaKwietna.Contracts.dll` do projektu Unity, dlatego trzeba go wykonać przed pierwszym otwarciem `client/` w Unity:

   ```bash
   dotnet build
   dotnet test
   ```

2. W Unity Hub wybierz *Add → Add project from disk* i wskaż katalog `client/`.
3. W edytorze Unity wybierz menu *Łąka Kwietna → Zbuduj grę (WebGL)*. Build trwa kilka minut i trafia do `src/LakaKwietna.Server/wwwroot`. Budowanie z linii poleceń opisuje [client/README.md](client/README.md).
4. Uruchom serwer:

   ```bash
   dotnet run --project src/LakaKwietna.Server
   ```

5. Otwórz `http://localhost:5276` w przeglądarce. Wpisz nazwę, wybierz liczbę graczy i kliknij *Utwórz grę*. Pozostali gracze otwierają ten sam adres, wpisują kod gry i klikają *Dołącz*, a gospodarz klika *Rozpocznij grę*. Każda karta przeglądarki to osobny gracz, więc do próby wystarczą dwie karty.

## Serwer

Serwer przy starcie wczytuje i sprawdza dane z `data/content/`, a potem nasłuchuje na `http://localhost:5276`:

| Adres | Co jest pod nim |
|---|---|
| `/hubs/game` | hub SignalR gry |
| `/health` | stan serwera: wczytane dane, liczba partii i ich limit |
| `/` | gra WebGL, jeśli jej pliki są w `src/LakaKwietna.Server/wwwroot` (albo w katalogu z ustawienia `WebGL:Path`); build: [client/README.md](client/README.md) |

Limity sesji (20 partii, 15 minut bezczynności), katalog gry i dozwolone adresy CORS ustawia się w `src/LakaKwietna.Server/appsettings.json`.

## Gra w sieci lokalnej

Domyślnie serwer przyjmuje tylko połączenia z tego samego komputera. Żeby grali inni w tej samej sieci (ten sam router):

1. Zbuduj grę WebGL (pliki muszą być w `src/LakaKwietna.Server/wwwroot`, patrz [client/README.md](client/README.md)).
2. Uruchom serwer w profilu `siec`, który nasłuchuje na wszystkich kartach sieciowych:

   ```bash
   dotnet run --project src/LakaKwietna.Server --launch-profile siec
   ```

3. Za pierwszym razem odblokuj port 5276 w Zaporze Windows. Windows zwykle sam o to pyta (zaznacz „Sieci prywatne”); można też dodać regułę w PowerShellu uruchomionym jako administrator:

   ```powershell
   New-NetFirewallRule -DisplayName "Laka Kwietna 5276" -Direction Inbound -Protocol TCP -LocalPort 5276 -Action Allow -Profile Private
   ```

4. Sprawdź adres IP komputera (`ipconfig`, wiersz „Adres IPv4”, np. `192.168.1.23`). Gracze otwierają w przeglądarce `http://192.168.1.23:5276`, a na tym komputerze dalej działa `http://localhost:5276`.

Gra łączy się z serwerem, z którego wczytała stronę, więc nie trzeba jej przebudowywać. Przez zwykłe `http` pod adresem innym niż `localhost` przeglądarka nie pozwala kopiować do schowka, więc przycisk kopiowania kodu albo linku w lobby nie zadziała; kod gry wystarczy przepisać. Sieć musi być oznaczona w Windows jako prywatna; w sieciach publicznych (np. uczelniana Wi-Fi z izolacją klientów) urządzenia często nie widzą się nawzajem. Do gry przez internet potrzebny jest tunel albo serwer z HTTPS.
