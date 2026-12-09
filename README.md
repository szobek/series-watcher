# Series Watcher

Windows asztali alkalmazás, amivel a **sorozat-** és **filmnézés** ott folytatható, ahol abbahagytad.

## Funkciók (v0.1)

- Sorozat- vagy filmmappa hozzáadása
- Videófájlok automatikus felismerése (`mkv`, `mp4`, `avi`, …)
- Epizódsorrend (`S01E01`, `1x01`, …)
- **Hol tartasz** jelzés: aktuális rész + időbélyeg
- **Folytatás** a mentett időponttól (VLC / MPC / PotPlayer / mpv seek)
- **VLC:** pozíció automatikus kiolvasása HTTP felületen (nem kell kézzel figyelni)
- Ha a rész majdnem a végén jár, sorozatnál automatikusan a következőre lép
- Más lejátszónál bezárás után kézi pozíció mentés marad fallbacknek
- Telepített médialejátszók felismerése (VLC, MPC-HC, PotPlayer, mpv, …)
- Választható lejátszó; ha nincs, a rendszer alapértelmezett programja

A progressz helyi JSON fájlban van:
`%LocalAppData%\SeriesWatcher\settings.json`

## Követelmények

- Windows 10/11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (önálló release buildhez nem kell SDK)

## Fejlesztés

```powershell
dotnet restore
dotnet build
dotnet run
```

## Tesztek

```powershell
dotnet test SeriesWatcher.sln
```

## Publikálás (önálló exe)

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

A kimenet: `publish\SeriesWatcher.exe`

## Release

Release-ek a GitHub Releases oldalon jelennek meg, ha készül hivatalos build.

## Licenc

MIT
