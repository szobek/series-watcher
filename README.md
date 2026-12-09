# Series Watcher

Windows asztali alkalmazás, amivel a **sorozat-** és **filmnézés** ott folytatható, ahol abbahagytad.

## Funkciók (v0.1)

- Sorozat- vagy filmmappa hozzáadása
- Videófájlok automatikus felismerése (`mkv`, `mp4`, `avi`, …)
- Epizódsorrend (`S01E01`, `1x01`, …)
- **Folytatás** a legutóbb elindított epizód / film után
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

## Publikálás (önálló exe)

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

A kimenet: `publish\SeriesWatcher.exe`

## Release

Release-ek a GitHub Releases oldalon jelennek meg, ha készül hivatalos build.

## Licenc

MIT
