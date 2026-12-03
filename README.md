# Jak uruchomić grę

Potrzebne są .NET SDK 9 i Unity 6000.6.7f1 z modułem *Web Build Support*. Wszystkie polecenia wpisuje się w PowerShellu w katalogu głównym repozytorium (`D:\planszowka\LakaKwietna`).

## 1. Zbuduj grę (raz i po każdej zmianie w kliencie)

Jeśli w `src\LakaKwietna.Server\wwwroot` jest już folder `Build`, ten krok można pominąć.

1. Zbuduj biblioteki wspólne. Polecenie kopiuje je też do projektu Unity:

   ```powershell
   dotnet build
   ```

2. Zbuduj grę WebGL. W edytorze Unity jest to menu *Łąka Kwietna → Zbuduj grę (WebGL)*. Można też z linii poleceń, przy zamkniętym edytorze (kilka minut):

   ```powershell
   & 'D:\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe' -batchmode -quit -projectPath client -buildTarget WebGL -executeMethod LakaKwietna.Client.EditorTools.WebGlBuild.BuildGame -logFile unity-build.log
   ```

## 2. Uruchom serwer

Gra tylko na tym komputerze:

```powershell
dotnet run --project src/LakaKwietna.Server
```

Gra z innymi komputerami w tej samej sieci (ten sam router):

```powershell
dotnet run --project src/LakaKwietna.Server --launch-profile siec
```

Serwer działa, dopóki okno PowerShella jest otwarte. Wyłącza się go klawiszami Ctrl+C.

## 3. Wejdź na adres

| Kto | Adres |
|---|---|
| Na komputerze z serwerem | http://localhost:5276 |
| Inni w tej samej sieci (tylko profil `siec`) | http://ADRES-IP:5276, np. http://192.168.1.23:5276 |

Adres IP komputera z serwerem pokazuje polecenie `ipconfig`, w wierszu „Adres IPv4”. Przy pierwszym uruchomieniu w profilu `siec` Windows zapyta o zaporę: trzeba zaznaczyć „Sieci prywatne” i zezwolić.

## 4. Zagraj

1. Wpisz nazwę, wybierz liczbę graczy i kliknij *Utwórz grę*.
2. Pozostali gracze otwierają ten sam adres, wpisują kod gry i klikają *Dołącz*.
3. Gospodarz klika *Rozpocznij grę*.

Każda karta przeglądarki to osobny gracz, więc grę można wypróbować sam, otwierając dwie karty.

Czy serwer działa, sprawdza adres http://localhost:5276/health.
