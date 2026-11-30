<p align="center"><img src="assets/lenshawk-256.png" width="128" alt="LensHawk icon"></p>

# LensHawk

A free photo management and editing app for Windows from **Bytehawk Studio**, part of the Hawk suite. It's meant to do the job of Adobe Lightroom: a catalog of all your photos with folders, collections and smart collections; star ratings, pick/reject flags, color labels and keywords; non-destructive RAW editing in Develop; and People, Map, Book, Slideshow, Print, Web gallery and Export. It uses Bytehawk's Hawkline look (the same left sidebar as GuardHawk, LedgerHawk, PixelHawk, ClipHawk and the other Hawk apps).

> **Preview (0.1.0): this is the shell.** A sample catalog of 24 photos opens in Lightroom-style Library and Develop workspaces: you can browse folders and collections, filter and sort, rate, flag and label photos (in memory), and move every Develop slider. Importing your own photos, actually editing them, and exporting are marked **coming soon**.

## What's in the shell

- **Hawkline sidebar:** Import photos, search, Home, Library, Develop, Import, People, Map, Book, Slideshow, Print, Web gallery, Export & share, your collections, light/dark mode and Settings.
- **Library:** Catalog (All Photographs, Previous Import), Folders, Collections and Smart Collections, Publish Services; a photo grid with pick/reject and edited badges, star ratings and color labels; filters (All, Picks, Rated, Edited, Rejected), sorting and a thumbnail-size slider; the filmstrip; and Histogram, Rating & Labels, Quick Develop, Keywords and Metadata (camera, lens, exposure, size, location) panels.
- **Lightroom keys:** arrows to move, 0–5 to rate, P pick, X reject, U unflag, 6–9 color labels, G Library, D/E/Enter Develop.
- **Develop:** Navigator, Presets, Snapshots and History; the photo on a dark stage with the filmstrip; Histogram and a tool strip (crop, healing, red eye, masking, denoise); and Basic, Tone Curve, Color Mixer, Color Grading, Detail, Lens Corrections, Transform, Effects and Calibration panels with 73 sliders (double-click to reset one, Reset for all).
- **Home:** recent imports, collections, smart collections, what's in this preview and what's coming.
- A "coming soon" page for every planned section, listing what it will do.
- Light and dark mode.

## Sample catalog

24 made-up photos in four collections (Landscapes, Utah road trip, Family, City nights) from five cameras, in CR3, NEF, ARW, RAF and JPEG. The pictures are drawn by the app as stand-ins; the people and places are made up.

## Planned

- Import from folders, memory cards, cameras and phones (add, copy or move), with duplicate detection, renaming and backups
- Real RAW processing with the Develop sliders, profiles, presets, history and snapshots
- Crop and straighten, healing, red eye, masking (subject, sky, brush, gradients) and AI denoise
- Keywords, metadata editing, smart collections and search
- People (face recognition on your own PC) and Map (geotagging, GPX tracks)
- Book, Slideshow, Print and Web gallery (upload with ShoreDrop)
- Export to JPEG, PNG, TIFF, HEIC, AVIF and DNG with watermarks and presets; edit in PixelHawk

## Run it

- **Installer:** `LensHawk-<version>-Setup.exe` from Releases (or through the Bytehawk Studio Launcher).
- **From source:** install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then double-click `run.bat`.
- **Build the exe, zip and installer:** `.\build.ps1` (needs Inno Setup 6: `winget install JRSoftware.InnoSetup`).

## Project layout

| Path | What |
|---|---|
| `src/LensHawk.Desktop` | WPF (.NET 8) app |
| `src/LensHawk.Desktop/Models` | Sample catalog, Library state, Develop panels, sidebar sections, icon names |
| `src/LensHawk.Desktop/Views` | Home, Library, Develop and "coming soon" pages, plus the drawn sample pictures |
| `src/LensHawk.Desktop/Services` | Settings, theme, self-test and screenshots (used by CI) |
| `installer/LensHawk.iss` | Inno Setup installer |
| `tools/` | Icon, icon-font and installer-image generators |

## Releasing

Change `<Version>` in `src/LensHawk.Desktop/LensHawk.Desktop.csproj` and push to `main`. GitHub Actions builds the app, runs the self-test and the installer test, takes screenshots, and publishes GitHub Release `v<version>` with the Setup .exe and a portable zip. The Bytehawk Studio Launcher installs and updates LensHawk from that release.

© 2026 Bytehawk Studio
