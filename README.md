# Series Watcher

Windows asztali alkalmazás, amivel a **sorozat-** és **filmnézés** ott folytatható, ahol abbahagytad — helyi mappákból, a telepített médialejátszóval.

[![Release](https://img.shields.io/github/v/release/szobek/series-watcher)](https://github.com/szobek/series-watcher/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**Aktuális verzió:** [v0.5.1](https://github.com/szobek/series-watcher/releases/tag/v0.5.1)

![Series Watcher főablak](docs/screenshots/main.png)

## Miért?

Ha a sorozatok és filmek a gépeden vannak (letöltött mappák), gyakran elveszik, hogy *hol tartottál*: melyik rész, hányadik perc. A Series Watcher:

1. Beolvassa a mappáidat
2. Megjegyzi az epizódot **és** az időbélyeget
3. Egy kattintással folytatja a választott lejátszóban (ajánlott: VLC)

## Telepítés

1. Töltsd le a legújabb `SeriesWatcher-v*-win-x64.zip` fájlt a [Releases](https://github.com/szobek/series-watcher/releases) oldalról
2. Csomagold ki egy tetszőleges mappába
3. Indítsd a `SeriesWatcher.exe`-t

Önálló (self-contained) build — **nem kell** külön .NET runtime.

### Ajánlott lejátszó

A teljes élményhez telepítsd a [VLC media player](https://www.videolan.org/vlc/)-t (ingyenes). VLC-vel működik:

- folytatás mentett időponttól (seek)
- pozíció automatikus kiolvasása lejátszás közben
- következő részek a lejátszási listában
- mellékelt felirat átadása

Az alkalmazásban van közvetlen **VLC letöltése** link is.

## Gyors kezdés

1. **Mappa hozzáadása** — válaszd ki a sorozat vagy film gyökérmappáját  
2. Válaszd ki a **médialejátszót** (VLC ajánlott)  
3. Kattints a **Folytatás most** / **Folytatás** gombra  
4. Ha abbahagyod, a progress mentődik (VLC-nél automatikusan)

## Funkciók (v0.5)

### Continue watching

A főképernyő tetején egy kiemelt kártya mutatja, hol tartottál utoljára: cím, epizód, időbélyeg. Egy gombbal azonnal folytatható.

### Könyvtár, keresés, szűrés

- Több mappa is hozzáadható (sorozat vagy film)
- Kereső a címek között
- Szűrő: **Összes** / **Új** / **Folyamatban** / **Megnézve**
- Státusz címkék és progress sáv minden tételnél
- Tiszta megjelenített címek (torrent / scene tagek levágása), **átnevezés** (F2 / jobb klikk)

### Progress és folytatás

- Epizódonkénti progress: rész + idő (pl. `S01E04 · 7:38`)
- **Folytatás** a mentett időponttól
- **Következő rész** / **Újrakezdés az elejétől**
- Manuális **Pozíció mentése…** dialógus
- **Fingerprint**: átnevezés után is megmarad a progress (nem csak fájlnévre támaszkodik)

### VLC integráció

- HTTP interfészen keresztül pozícióolvasás és seek
- Következő epizódok automatikusan a playlistben
- Mellékelt `.srt` / `.ass` felirat átadása, ha megtalálható
- VLC hiányában más telepített lejátszó is választható (korlátozottabb resume)

### Statisztika

![Nézési statisztika](docs/screenshots/stats.png)

Opcionális ablak a könyvtár állapotáról:

- összes rögzített nézési idő
- sorozat / film darabszám
- kész / folyamatban státuszok
- megnézett epizódok száma

### Nyelv és témák

- Nyelv: **English** (alapértelmezett) / **Magyar** — a fejlécben váltható, mentődik
- Téma: **Midnight**, **Forest**, **Amber**, **Daylight**

### Kényelem

| Billentyű | Művelet        |
|-----------|----------------|
| `Enter`   | Folytatás      |
| `N`       | Következő rész |
| `S`       | Statisztika    |

- **Tálcaikon**: minimalizáláskor a tálcára kerül (az X bezárja az appot)
- Sötét, átlátható UI
- Beállítások: `%LocalAppData%\SeriesWatcher\settings.json`
- Hibák naplója: `%LocalAppData%\SeriesWatcher\crash.log`

## Képernyőképek

| Főablak | Statisztika |
|---------|-------------|
| ![Főablak](docs/screenshots/main.png) | ![Statisztika](docs/screenshots/stats.png) |

## Adatok és adatvédelem

- Minden adat **helyben** marad a gépeden
- Nincs fiók, nincs felhő, nincs külső metadata API (TMDB stb.)
- A könyvtár útvonalai és a progress a `settings.json`-ban tárolódik

## Fejlesztés

### Követelmények

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Parancsok

```powershell
dotnet restore
dotnet build
dotnet run --project SeriesWatcher.csproj
dotnet test SeriesWatcher.sln
```

### Publikálás (single-file)

```powershell
dotnet publish SeriesWatcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

### Projektstruktúra (röviden)

```
SeriesWatcher/
├── MainWindow.xaml(.cs)     # fő UI
├── StatsWindow.xaml(.cs)    # statisztika
├── Models/                  # LibraryItem, progress, settings
├── Services/                # scanner, VLC, progress, felirat, fingerprint
├── ViewModels/              # listák, progress sávok
└── SeriesWatcher.Tests/     # xUnit tesztek
```

## Verziótörténet

### [v0.5.1](https://github.com/szobek/series-watcher/releases/tag/v0.5.1)

- Playback race / restart progress / VLC playlist mentés javítások
- Atomi settings mentés + backup, kereső debounce, lokalizációs apróságok

### [v0.5.0](https://github.com/szobek/series-watcher/releases/tag/v0.5.0)

- Nyelvválasztó: **English** (alapértelmezett) / **Magyar**
- Teljes UI lokalizáció (menük, dialógusok, státuszok)

### [v0.4.2](https://github.com/szobek/series-watcher/releases/tag/v0.4.2)

- Címek átnevezése (gomb + F2)
- Jobb klikkes menü a könyvtárlistán

### [v0.4.1](https://github.com/szobek/series-watcher/releases/tag/v0.4.1)

- Daylight / primary gomb kontraszt javítva
- Magasabb főablak és dialógusok (`SizeToContent`)

### [v0.4.0](https://github.com/szobek/series-watcher/releases/tag/v0.4.0)

- Választható UI témák: Midnight, Forest, Amber, Daylight (mentődik)
- DynamicResource brushok, Continu watching panel a témához igazodik

### [v0.3.1](https://github.com/szobek/series-watcher/releases/tag/v0.3.1)

- Keresőben a betűbillentyűk (`N`, `S`) nem indítanak többé gyorsműveletet; az `Enter` továbbra is folytat

### [v0.3.0](https://github.com/szobek/series-watcher/releases/tag/v0.3.0)

- Continue watching, kereső, szűrő, progress sávok
- VLC playlist / queue, fingerprint, felirat, tiszta címek
- Statisztika, tray, gyorsbillentyűk
- Indítási crash javítva (`ProgressBar` OneWay kötés)

### [v0.2.0](https://github.com/szobek/series-watcher/releases/tag/v0.2.0)

- Hol tartasz jelzés + időbélyeg, VLC HTTP seek / pozícióolvasás

### [v0.1.x](https://github.com/szobek/series-watcher/releases)

- Első nyilvános kiadás: mappa + lejátszó, folytatás alapok

## Licenc

[MIT](LICENSE)
