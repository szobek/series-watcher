# Series Watcher

Windows asztali alkalmazás, amivel a **sorozat-** és **filmnézés** ott folytatható, ahol abbahagytad.

## Funkciók (v0.3)

- **Continue watching** kezdőkártya
- Sorozat-/filmmappa hozzáadása, keresés és szűrés (új / folyamatban / megnézve)
- Tiszta címek (torrent/scene tagek levágása)
- Epizódonkénti progress sáv + fingerprint (átnevezés után is megmarad)
- **Folytatás** mentett időponttól (VLC HTTP seek)
- VLC: automatikus pozícióolvasás + következő részek a lejátszási listában
- Mellékelt `.srt` / `.ass` felirat átadása
- Statisztika (nézési idő, kész címek)
- Tálcaikon (minimalizáláskor), billentyűk: `Enter` folytatás, `N` következő, `S` statisztika
- VLC letöltő link (ingyenes)

Progress: `%LocalAppData%\SeriesWatcher\settings.json`

## Követelmények

- Windows 10/11
- Ajánlott: [VLC](https://www.videolan.org/vlc/)

## Fejlesztés

```powershell
dotnet restore
dotnet build
dotnet run
dotnet test SeriesWatcher.sln
```

## Publikálás

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

## Licenc

MIT
