# KeyQuest

KeyQuest ist eine native Windows-App, mit der man Windows-Tastenkürzel lernt. Die
Shortcuts sind nach einem gewichteten Nutzen-Score sortiert; daraus ergeben sich die
Tiers **S, A, B und C**. Vier Lernmodi, XP/Level, Streak, Tagesziel, Badges, Heatmap
und Spaced Repetition sorgen dafür, dass man nicht nur einmal übt.

**Vollständig offline:** keine Konten, keine Telemetrie, keine externen Dienste.
Alle Daten liegen unter `%LOCALAPPDATA%\KeyQuest`.

---

## Download

Fertige Windows-Builds liegen unter **Releases** (rechts in der Seitenleiste).

**Empfohlen: Installer.** `KeyQuest-<Version>-win-x64-setup.exe` herunterladen und
ausführen. Er installiert die komplette App nach `C:\Program Files\KeyQuest`, legt
einen Startmenü-Eintrag an und bietet optional eine Desktop-Verknüpfung an. Dafür
sind Administratorrechte nötig. Lernstand, Statistik und Einstellungen bleiben unter
`%LOCALAPPDATA%\KeyQuest` und bleiben beim Aktualisieren oder Deinstallieren erhalten.

**Portable Variante.** `KeyQuest-<Version>-win-x64.zip` herunterladen und
**vollständig** entpacken – die exe braucht die Dateien daneben, u. a.
`resources.pri` und die Windows-App-SDK-DLLs. `KeyQuest.exe` starten. Keine
Installation, keine Administratorrechte, kein separates .NET nötig; die Runtime ist
im Paket enthalten.

`KeyQuest-win-x64.exe` liegt zusätzlich als einzelne Datei bereit. Sie allein
startet nicht zuverlässig, weil `resources.pri` und die Windows-App-SDK-DLLs fehlen;
bitte Installer oder ZIP verwenden.

Die Builds sind nicht signiert, daher meldet sich SmartScreen beim ersten Start:
**Weitere Informationen → Trotzdem ausführen**. Die MIT-Lizenz liegt jedem Paket bei.

Die Oberfläche startet auf Deutsch; unter *Einstellungen → Sprache* lässt sie sich
auf Englisch umstellen (inklusive Shortcut-Beschreibungen und Tastennamen).

Voraussetzungen: Windows 10 (1809+) oder Windows 11, x64. Für ARM64 selbst bauen
(siehe [Build und Start](#build-und-start)).

> Die Builds entstehen automatisch in GitHub Actions unter Windows. Ein
> vollständiger Durchlauf der Oberfläche auf einem Windows-Rechner steht noch aus;
> Rückmeldungen zu Startproblemen sind willkommen.

---

## Funktionen

- **129 Shortcuts** in SQLite, sieben Kategorien, Filter nach Tier/Kategorie/Suche.
- **Deutsch und Englisch**: die komplette Oberfläche, alle Kategorien und alle
  129 Shortcut-Beschreibungen sind zweisprachig. Umschalten unter
  *Einstellungen → Sprache*, ohne Neustart.
- **Gewichteter Score** statt fester Liste:
  `0,4·Wichtigkeit + 0,3·Häufigkeit + 0,2·Zeitersparnis + 0,1·(6−Schwierigkeit)`
  → S ≥ 4,50, A ≥ 3,80, B ≥ 3,00, sonst C. S-Tier ist Standard.
- **Keycaps**: „Strg + Umschalt + Esc“ als einzelne Tastenkacheln; Modifier-Reihenfolge
  und Groß-/Kleinschreibung werden normalisiert.
- **Lernkarten**: Kürzel → Lösung aufdecken → Gewusst / Nicht gewusst.
- **Quiz**: 4 Optionen, 10 Fragen pro Runde, zufällig aus dem gewählten Tier.
- **Drill**: echte Tastatureingabe, Live-Anzeige der gedrückten Tasten,
  60-Sekunden-Timer, Zeitbonus.
- **Spaced Repetition**: SM-2-light, fällige Kürzel zuerst, falsche Antworten
  wandern in die Wiederholungsqueue.
- **Gamification**: XP je Tier (S 20, A 15, B 10, C 5), Level mit Fortschrittsbalken,
  Tagesstreak, Tagesziel, Tagesherausforderung, Wochenbestenliste, sechs Badges,
  12-Wochen-Heatmap, Genauigkeit und Reaktionszeit.
- **UX**: Mica (Win11) mit Acrylic-Fallback, Dark/Light/System, Fluent Design,
  Tastaturbedienung, Hilfe über `?`/`F1`, deutsche und englische UI, Tastennamen
  folgen der Sprache (optional umschaltbar).
- **Onboarding** für Office / Developer / Power-User mit personalisierter Startliste.
- **Einstellungen** inklusive JSON-Export/-Import und Zurücksetzen des Fortschritts.
- **Feedback**: dezente, im Speicher erzeugte Töne und Konfetti bei Level-Up/Badges,
  global abschaltbar.

Die vollständige Liste aller Shortcuts mit Kategorie, Score und Tier steht in
[`docs/shortcuts.md`](docs/shortcuts.md).

---

## Architektur

```
KeyQuest.sln
├─ src/
│  ├─ KeyQuest.Core/                 net8.0, ohne UI-Abhängigkeiten
│  │  ├─ Models/                     ShortcutItem, Progress, Badges, Settings, Statistik
│  │  ├─ Logic/                      KeyChord-Parser, Scoring, SM-2, XP/Level, SessionPlanner
│  │  ├─ Data/                       Database, SeedData.g.cs, Repositories
│  │  └─ Services/                   Settings, Gamification, Export/Import
│  └─ KeyQuest/                      WinUI 3 (Windows App SDK, .NET 8)
│     ├─ Views/                      Dashboard, Bibliothek, Lernen, Karten, Quiz, Drill,
│     │                              Statistik, Einstellungen, Onboarding
│     ├─ ViewModels/                 MVVM mit CommunityToolkit.Mvvm
│     ├─ Controls/                   KeycapStrip, HeatmapControl, ConfettiOverlay
│     ├─ Converters/                 Visibility, Tier-Farben, Badge-Opacity, Feedback
│     └─ Services/                   Composition Root, Töne, Dateipicker, Navigation
├─ tests/KeyQuest.Core.Tests/        xUnit für Parser, Score, SM-2, Seed, Sessions
├─ tools/seed/                       shortcuts.json + Generator/Validator
├─ tools/installer/                  Inno-Setup-Skript fuer die setup.exe
└─ docs/shortcuts.md                 automatisch erzeugte Shortcut-Liste
```

MVVM-Trennung:

- **Views** enthalten nur Layout und unvermeidbare UI-Ereignisse (Tastatur-Fokus,
  Dateidialoge, Bestätigungsdialoge).
- **ViewModels** halten Zustand und Commands und sprechen ausschließlich mit
  Core-Services/Repositories.
- **Core** enthält die gesamte Fachlogik und ist ohne WinUI testbar.
- **SQLite** ist die einzige Persistenz; es gibt keine Netzwerkschicht.

### Warum eine Core-Bibliothek?

Parser, Score, SM-2, XP-Kurve, Badge-Regeln und Seed-Prüfung lassen sich so ohne
Windows-UI testen. Die WinUI-Schicht ist dadurch dünn und die `x:Bind`-Flächen klein.

---

## Datenmodell

Datei: `%LOCALAPPDATA%\KeyQuest\keyquest.db` (SQLite, WAL-Modus).

| Tabelle | Inhalt |
| --- | --- |
| `Shortcuts` | Id, Keys, Kategorie, Beschreibung, Tier, Importance, Frequency, TimeSaving, Difficulty, WindowsVersion, Tags |
| `Progress` | ShortcutId, SM-2-Felder (Repetitions, EaseFactor, IntervalDays, DueUtc), Zähler, Ø-Reaktionszeit, Mastered |
| `ReviewLog` | jede Antwort mit Modus, richtig/falsch, Reaktionszeit, lokalem Tag und Stunde |
| `Sessions` | abgeschlossene Runden mit Modus, Start/Ende, Anzahl, Treffern und XP |
| `DailyStats` | XP, Antworten, Treffer, Drills und Reaktionssummen pro lokalem Tag |
| `UnlockedBadges` | freigeschaltete Badges mit Zeitstempel |
| `Settings` | Key/Value für Theme, Sounds, Konfetti, Tagesziel, Standard-Tier, UI-Sprache (`de`/`en`), Tastennamen, Onboarding, Persona |

Beim ersten Start wird der Seed in einer Transaktion eingespielt und für jeden
Shortcut eine fällige Fortschrittszeile angelegt. Ist die Datei beschädigt, wird sie
mit Zeitstempel als `.bak-…` gesichert und eine frische Datenbank erzeugt. Der
Fortschritt übersteht einen Neustart, weil alle Änderungen sofort geschrieben werden.

### Export / Import

Der JSON-Export enthält Fortschritt, Sessions, Tagesstatistik, Badges und
Einstellungen. Der Import ersetzt den aktuellen Stand vollständig; vorher wird ein
Bestätigungsdialog angezeigt. Shortcut-IDs werden über den Key (nicht über die
Datenbank-Id) abgebildet, damit ein Import auch nach einem Neuaufbau funktioniert.

---

## Priorisierung

```
Score = 0,4·Wichtigkeit + 0,3·Häufigkeit + 0,2·Zeitersparnis + 0,1·(6−Schwierigkeit)
```

Alle Faktoren liegen zwischen 1 und 5. Der Score wird auf zwei Nachkommastellen
gerundet, damit die Grenzen exakt greifen.

| Tier | Score | Bedeutung |
| --- | --- | --- |
| S | ≥ 4,50 | Sofort lernen |
| A | ≥ 3,80 | Sehr nützlich |
| B | ≥ 3,00 | Später kennen |
| C | < 3,00 | Nischenwissen |

Aktuelle Verteilung: **S 17, A 33, B 50, C 29** (129 Shortcuts).

Die Faktoren stehen in `tools/seed/shortcuts.json`. Nach einer Änderung:

```bash
python3 tools/seed/generate.py
```

Das Skript prüft Duplikate (normalisiert, also unabhängig von Modifier-Reihenfolge),
Faktor-Grenzen, Kategorien und die erwarteten Spec-Tiers. Es erzeugt
`src/KeyQuest.Core/Data/SeedData.g.cs` und `docs/shortcuts.md`. Die C#-Datei ist
bewusst generiert und sollte nicht von Hand bearbeitet werden.

---

## Lern- und Gamification-Logik

- **SM-2-light**: richtig → Ease +0,1 (max. 2,8), Intervalle 1 → 3 → `Interval·Ease`;
  falsch → Ease −0,2 (min. 1,3), Wiederholungen zurück auf 0, fällig nach einem Tag.
  `Mastered` nach vier richtigen Antworten in Folge.
- **Wiederholungsqueue**: in der Wiederholung werden falsch beantwortete Karten
  einmal erneut ans Ende der Session gehängt.
- **Drill-Zeitbonus**: `clamp(round((4000 − ms) / 400), 0, 10)` zusätzliche XP.
- **Level**: Level 1 ab 0 XP, Level 2 ab 100 XP, danach +50 XP Bedarf pro Stufe
  (250, 450, 700, 1000 …).
- **Streak**: aufeinanderfolgende lokale Tage mit mindestens einer Antwort; heute
  ohne Aktivität lässt die Serie bis Tagesende stehen.
- **Tagesziel**: Standard 50 XP, einstellbar von 10 bis 500.
- **Tagesherausforderung**: fünf Kürzel aus S/A, deterministisch aus dem Datum
  abgeleitet, damit sie nach einem Neustart stabil bleibt; ab vier Treffern +25 XP.
- **Wochenbestenliste**: die besten eigenen Sessions seit Montag (offline, ohne
  Accounts – bewusst keine erfundene globale Rangliste).
- **Badges**: Erste 10, S-Tier gemeistert, 7 Tage am Stück, Perfekte Runde,
  100 Drills, Nachtlerner (22–5 Uhr).
- **Heatmap**: 84 Tage, Intensität nach Tages-XP.

---

## Bedienung

| Taste | Aktion |
| --- | --- |
| `F1` oder `?` | Hilfe öffnen |
| `Tab` / Pfeiltasten | durch Navigation und Schaltflächen wandern |
| `Leertaste` | fokussierte Schaltfläche auslösen; Karteikarte aufdecken |
| `1` / `2` | Karteikarte: nicht gewusst / gewusst |
| `1` – `4` | Quiz: Antwortoption wählen |
| echte Tastatur | Drill: angezeigtes Kürzel drücken |

**Drill-Sicherheit:** Windows fängt viele Kürzel selbst ab. `Win+L` sperrt den PC,
`Alt+F4` schließt die App, `Strg+Umschalt+Esc` öffnet den Task-Manager. Solche
Systemkürzel werden im Drill deshalb übersprungen (mit Hinweis in der UI) und nur in
Quiz und Lernkarten geübt. Win-Kombinationen sind im Drill generell deaktiviert.
Die Anzahl der übersprungenen Kürzel steht auf der Drill-Seite.

---

## Voraussetzungen

- Windows 10 (1809+) oder Windows 11, x64 oder ARM64.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- Visual Studio 2022 (17.8+) mit Workload **„WinUI application development“**
  (oder entsprechenden Windows App SDK Build-Tools) für den XAML-Compiler.
- Zum Neugenerieren des Seeds: Python 3.9+.

Die App ist **unpackaged** (`WindowsPackageType=None`) und benötigt kein MSIX, keine
Installation und keine Administratorrechte. Die Windows App SDK Runtime ist
selbstenthaltend eingebunden (`WindowsAppSDKSelfContained`).

---

## Build und Start

Im Projektordner (PowerShell oder Git Bash):

```powershell
dotnet restore
dotnet build src/KeyQuest/KeyQuest.csproj -c Release -p:Platform=x64
```

Direkt starten:

```powershell
dotnet run --project src/KeyQuest/KeyQuest.csproj -c Debug -p:Platform=x64 -r win-x64
```

Verteilbaren Ordner erzeugen (self-contained, inkl. .NET Runtime). Dafür MSBuild aus
Visual Studio verwenden, nicht `dotnet publish`: nur dort liegen die Appx/MRT-Tasks,
die Windows App SDK 1.6 zum Erzeugen der `resources.pri` braucht.

```powershell
msbuild src/KeyQuest/KeyQuest.csproj /restore /t:Publish `
  /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 `
  /p:SelfContained=true /p:WindowsAppSDKSelfContained=true `
  "/p:PublishDir=$PWD/publish/"

# Die erzeugte PRI muss für die unpackaged App resources.pri heißen:
Copy-Item src\KeyQuest\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\KeyQuest.pri `
  publish\resources.pri -Force
```

Danach `publish\KeyQuest.exe` starten. Für ARM64 `-p:Platform=ARM64 -r win-arm64`
verwenden. Genau diese Schritte führt auch
[`.github/workflows/windows-build.yml`](.github/workflows/windows-build.yml) aus;
bei einem Tag `v*` werden ZIP, portable exe und Installer automatisch an ein Release
gehängt.

### Installer lokal bauen

Mit installiertem Inno Setup 6:

```powershell
iscc "-dMyAppVersion=1.0.0" "-dMySourceDir=$PWD\publish" tools\installer\KeyQuest.iss
```

Das Ergebnis liegt als `KeyQuest-1.0.0-win-x64-setup.exe` im Projektordner.

### Tests und Seed-Prüfung

```powershell
dotnet test tests/KeyQuest.Core.Tests/KeyQuest.Core.Tests.csproj
python3 tools/seed/generate.py
```

Die Tests decken ab: Modifier-Reihenfolge/Groß-/Kleinschreibung, deutsche und
englische Keycap-Namen, Spezialtasten, Drill-Sicherheitsfilter, Score-Grenzen,
XP-Tabelle, Level-Kurve, SM-2, Seed-Eindeutigkeit, Spec-Tiers, Tages-Challenge-
Determinismus, Quiz-Optionen und Badge-Regeln.

> Der XAML-Compiler von WinUI 3 läuft nur unter Windows. Auf Linux/macOS lässt sich
> die Core-Logik testen, die App selbst aber nicht bauen.

---

## Daten, Datenschutz und Zurücksetzen

- Datenbank: `%LOCALAPPDATA%\KeyQuest\keyquest.db`
- Fehlerprotokoll (nur bei Abstürzen): `%LOCALAPPDATA%\KeyQuest\error.log`
- Kein Netzwerkzugriff, keine Telemetrie, keine Accounts, keine externen Assets.
- „Fortschritt zurücksetzen“ löscht Lernstand, Sessions, Statistik und Badges;
  Einstellungen bleiben. Alternativ den Ordner `%LOCALAPPDATA%\KeyQuest` löschen.
- Vor einem Import ein JSON-Backup exportieren.

---

## Bewusste Grenzen

- **Kein globaler Tastatur-Hook.** Der Drill reagiert nur, wenn das KeyQuest-Fenster
  den Fokus hat. Das ist sicherer und verhindert, dass die App systemweit Tasten
  abfängt.
- **Systemkürzel im Drill deaktiviert** (siehe oben). Das betrifft u. a. Win+L,
  Alt+F4, Alt+Tab und Strg+Umschalt+Esc.
- **Win-Taste im Drill:** Windows verarbeitet die Win-Taste selbst; sie ist deshalb
  als Modifier im Drill nicht zugelassen.
- **Wochenbestenliste statt globalem Ranking:** Ohne Konten und Netzwerk gibt es
  keine sinnvolle globale Rangliste. KeyQuest zeigt die eigenen Wochen-Sessions.
- **Kuratierter Katalog:** 129 Kürzel, keine automatische Erkennung installierter
  Apps. Neue Einträge kommen über `tools/seed/shortcuts.json` und den Generator.
- **Mica** gibt es ab Windows 11; unter Windows 10 wird automatisch auf Acrylic
  zurückgefallen.

---

## Akzeptanzkriterien – Umsetzung

| Kriterium | Umsetzung |
| --- | --- |
| Läuft ohne Internet und Login | keine Netzwerkabhängigkeiten, keine Accounts; SQLite lokal |
| Fortschritt übersteht Neustart | jede Antwort wird sofort in SQLite geschrieben |
| Modifier-Reihenfolge egal, Groß-/Kleinschreibung egal | `KeyChord` normalisiert und vergleicht Modifier-Menge + Haupttaste |
| S-Tier standardmäßig zuerst, Filter sofort | Standard-Tier S, Bibliotheksfilter reagieren bei jeder Änderung |
| Keine englischen UI-Texte, keine externen Dienste | deutsche Oberfläche als Standard; komplette englische Oberfläche optional in den Einstellungen |
| Vier Lernmodi | Karteikarten, Quiz, Drill, Spaced Repetition |
| ~120 Shortcuts, gewichteter Score | 129 Einträge, Formel und Tiers im Seed-Validator geprüft |
| Gamification | XP, Level, Streak, Tagesziel, Challenge, Wochenliste, 6 Badges, Heatmap |
| Onboarding | Office / Developer / Power-User mit personalisierter Startliste |
| Einstellungen | Tiers, Sounds, Theme, Tagesziel, JSON-Export/-Import |
| Responsiv ab 1024 px | Dashboard wechselt unter 1100 px auf eine Spalte; übrige Seiten scrollen |

---

## Projektstand

Der Quellcode ist vollständig. `KeyQuest.Core` baut auch unter Linux/macOS, dort
laufen die 75 Core-Tests und der Seed-Validator (inkl. Prüfung, dass jeder Shortcut
eine englische Beschreibung hat). Die WinUI-App wird in GitHub Actions unter Windows
gebaut und als self-contained ZIP, portable exe und Inno-Setup-Installer
veröffentlicht. Ein Laufzeittest der Oberfläche auf einem Windows-Rechner steht noch
aus.

---

## Lizenz

[MIT](LICENSE) – freie Nutzung, Veränderung und Weitergabe mit Copyright-Hinweis.

Marken- und Produktnamen (Windows, Office, Visual Studio usw.) gehören ihren jeweiligen
Inhabern; das Projekt steht in keiner Verbindung zu Microsoft.
