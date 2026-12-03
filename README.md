# Klient Unity – jak uruchomić grę

## Co trzeba pobrać

- [.NET SDK 9](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Unity Hub](https://unity.com/download), a w nim Unity w wersji **6000.6.7f1** z dodatkiem **Web Build Support**
- [Git](https://git-scm.com/downloads)

W Unity Hub trzeba się zalogować i aktywować darmową licencję *Personal*, inaczej gra się nie zbuduje.

## Przygotowanie (tylko za pierwszym razem)

Otwórz PowerShell i wpisz po kolei:

```powershell
git clone https://github.com/Jan00o/LakaKwietna.git
cd LakaKwietna
dotnet build
& 'C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe' -batchmode -quit -projectPath client -buildTarget WebGL -executeMethod LakaKwietna.Client.EditorTools.WebGlBuild.BuildGame -logFile unity-build.log
```

Ostatnie polecenie buduje grę i trwa kilka minut. Jeśli Unity jest zainstalowane w innym miejscu, popraw ścieżkę na początku polecenia.

## Opcja 1: gra na jednym komputerze

```powershell
dotnet run --project src/LakaKwietna.Server
```

Wejdź w przeglądarce na **http://localhost:5276**. Każda karta przeglądarki to osobny gracz.

## Opcja 2: serwer dla innych komputerów w tej samej sieci

```powershell
dotnet run --project src/LakaKwietna.Server --launch-profile siec
```

Gdy Windows zapyta o zaporę, kliknij *Zezwól*. Sprawdź adres komputera poleceniem `ipconfig` (wiersz „Adres IPv4”). Pozostali gracze wchodzą na **http://ADRES-IP:5276**, np. http://192.168.1.23:5276.

## Gra

Jedna osoba wpisuje nazwę i klika *Utwórz grę*. Pozostali wpisują kod gry i klikają *Dołącz*. Gdy wszyscy są w lobby, gospodarz klika *Rozpocznij grę*.

Serwer wyłącza się klawiszami **Ctrl+C**.

## Kod

| Katalog | Zawartość |
|---|---|
| `Assets/Scripts/Game` | Ekrany gry, połączenie z serwerem, plan tury |
| `Assets/Scripts/Board` | Rysowanie łąki i sklepu, scena `Plansza` |
| `Assets/Scripts/Network` | Połączenie z hubem SignalR przez JavaScript, test połączenia |
| `Assets/Plugins/WebGL` | Wtyczki JavaScript: klient SignalR, pamięć karty i schowek |
| `Assets/WebGLTemplates/LakaKwietna` | Strona HTML gry i biblioteka `@microsoft/signalr` |
| `Assets/Editor` | Polecenia menu *Łąka Kwietna*: tworzenie scen i build WebGL |
