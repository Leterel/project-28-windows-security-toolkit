# Windows Security Toolkit

Portable Windows security diagnostics for beginners,
repair cafés, IT technicians and administrators.

## Deutsch

1. EXE aus dem GitHub-Release herunterladen.
2. SHA256-Prüfsumme kontrollieren.
3. EXE per Rechtsklick als Administrator starten.
4. Umfassende Sicherheitsprüfung auswählen.
5. Ergebnisse prüfen und bei Bedarf Bericht speichern.

Keine Installation erforderlich, sofern das benötigte
.NET Framework bereits vorhanden ist.

## English

Download the executable from GitHub Releases, verify
its SHA256 checksum and run it as administrator.
Select the comprehensive security audit or individual checks.

## CLI

- --help
- --version
- --tui
- --status
- --system-info
- --scan quick
- --scan full
- --scan max
- --update-signatures
- --ascii

## Build

    dotnet build src/WindowsSecurityToolkit -c Release

## Requirements

Windows with .NET Framework 4.6 or later and
compatible Windows PowerShell security cmdlets.

Administrator privileges are required for several checks.

## Limitations

- This toolkit is not an independent antivirus engine.
- Microsoft Defender may quarantine detected files according
  to its existing configuration.
- A successful scan does not guarantee a clean computer.
- Scan progress and ETA depend on the underlying Windows tools.
- Pause, resume and reliable cancellation are not implemented.
- Legacy Windows and ARM64 compatibility are not fully tested.
- JSON reports contain the console transcript and metadata.
- Reports may contain private system information.
- Defender and Windows may use their configured online services.
- The executable is not Authenticode-signed.

## License

MIT

## Dokumentationsabgleich (12.12.2026)

**Repository-Zweck:** Projekt 28 · Windows Security Toolkit — Portables Open-Source-Werkzeugpaket für Windows 11, Systemsicherheit, IT-Hilfe und Systemwartung.

**Erfasste Sprachen:** PowerShell, C#. Der Dateibaum enthält 21 Dateien. Dies ist eine Bestandsaufnahme, kein Build- oder Laufzeitnachweis.

**Plattformen:** Die oben dokumentierten Ziele und Einschränkungen bleiben maßgeblich; keine pauschale Flutter-Migration oder zusätzliche Plattformfreigabe.

**Website/Hosting:** Keine Homepage in den Repository-Metadaten eingetragen; bestehende Hosting-Angaben oben bleiben maßgeblich.
