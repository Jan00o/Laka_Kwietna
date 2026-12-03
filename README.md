# Łąka Kwietna

Sieciowa wersja gry planszowej „Łąka Kwietna” dla 2–5 graczy, powstała w ramach pracy inżynierskiej. Gra działa w przeglądarce (Unity WebGL) i łączy się z serwerem ASP.NET Core SignalR, który pilnuje zasad i przechowuje stan partii.

## Wymagania

- [.NET SDK 9](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Unity Hub](https://unity.com/download) z edytorem **Unity 6000.6.7f1** i modułem **Web Build Support**
- przeglądarka Chrome, Edge albo Firefox

## Uruchomienie

Pliki gry WebGL nie są w repozytorium, więc za pierwszym razem trzeba je zbudować w Unity.

1. Pobierz repozytorium i zbuduj część w .NET. `dotnet build` kopiuje też biblioteki z zasadami gry do projektu Unity, dlatego musi być przed otwarciem Unity:

   ```bash
   git clone https://github.com/Jan00o/LakaKwietna.git
   cd LakaKwietna
   dotnet build
   ```

2. W Unity Hub wybierz *Add → Add project from disk* i wskaż katalog `client`. Pierwsze otwarcie trwa kilka minut.
3. W edytorze Unity wybierz menu *Łąka Kwietna → Zbuduj grę (WebGL)*. Po kilku minutach gra trafi do `src/LakaKwietna.Server/wwwroot`. Unity można potem zamknąć.
4. Uruchom serwer:

   ```bash
   dotnet run --project src/LakaKwietna.Server
   ```

5. Otwórz w przeglądarce **http://localhost:5276**.

Przy kolejnych uruchomieniach wystarczą kroki 4 i 5.

## Jak zagrać

1. Wpisz nazwę, wybierz liczbę graczy i kliknij *Utwórz grę*.
2. Pozostali gracze otwierają ten sam adres, wpisują kod gry i klikają *Dołącz*.
3. Gospodarz klika *Rozpocznij grę*.

Każda karta przeglądarki to osobny gracz, więc grę można wypróbować samemu w dwóch kartach.

## Gra z innymi komputerami w tej samej sieci

1. Uruchom serwer w profilu `siec`:

   ```bash
   dotnet run --project src/LakaKwietna.Server --launch-profile siec
   ```

2. Gdy Windows zapyta o zaporę, zezwól na dostęp w sieciach prywatnych.
3. Sprawdź adres IP komputera z serwerem (`ipconfig`, wiersz „Adres IPv4”). Pozostali gracze otwierają **http://ADRES-IP:5276**, np. http://192.168.1.23:5276.

W sieciach publicznych, np. uczelnianym Wi-Fi, komputery często się nie widzą. Przez adres inny niż `localhost` nie działa też przycisk kopiowania kodu, więc kod gry trzeba przepisać.

## Testy

```bash
dotnet test
```

## Zawartość repozytorium

| Katalog | Zawartość |
|---|---|
| `src/LakaKwietna.Core` | Zasady gry i liczenie punktów, wspólne dla serwera i klienta |
| `src/LakaKwietna.Contracts` | Komunikaty między klientem a serwerem |
| `src/LakaKwietna.Server` | Serwer gry |
| `client` | Projekt Unity: gra w przeglądarce ([client/README.md](client/README.md)) |
| `data/content` | Dane gry w JSON: parametry, kafelki, karty celów, cele osobiste |
| `tests` | Testy jednostkowe i integracyjne |
| `docs` | Dokumentacja projektu, od [docs/00-harmonogram.md](docs/00-harmonogram.md) |
