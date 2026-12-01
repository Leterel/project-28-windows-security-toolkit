using System;

namespace WindowsSecurityToolkit;

internal static class SecurityAudit
{
    internal const string Command = @"
$failed = 0

function Invoke-Check {
    param([string]$Name, [scriptblock]$Action)

    Write-Output ''
    Write-Output ('========== ' + $Name + ' ==========')

    try {
        & $Action
        Write-Output '[OK] Abfrage abgeschlossen.'
    }
    catch {
        $script:failed++
        Write-Output ('[PRUEFEN] ' + $_.Exception.Message)
    }
}

Invoke-Check 'Microsoft Defender' {
    $d = Get-MpComputerStatus -ErrorAction Stop

    $d | Select-Object AntivirusEnabled,
        RealTimeProtectionEnabled,
        BehaviorMonitorEnabled,
        IsTamperProtected,
        DefenderSignaturesOutOfDate,
        AntivirusSignatureLastUpdated,
        QuickScanEndTime,
        FullScanEndTime | Format-List | Out-String

    if (-not $d.AntivirusEnabled) {
        Write-Output '[HINWEIS] Defender nicht aktiv. Anderen Virenschutz pruefen.'
    }

    if (-not $d.RealTimeProtectionEnabled) {
        Write-Output '[HINWEIS] Defender-Echtzeitschutz nicht aktiv.'
    }

    if ($d.DefenderSignaturesOutOfDate) {
        Write-Output '[HINWEIS] Signaturen aktualisieren.'
    }
}

Invoke-Check 'Installierter Virenschutz' {
    Get-CimInstance -Namespace root/SecurityCenter2 `
        -ClassName AntiVirusProduct |
        Select-Object displayName |
        Format-Table | Out-String
}

Invoke-Check 'Windows Firewall' {
    $profiles = Get-NetFirewallProfile

    $profiles | Select-Object Name,Enabled |
        Format-Table | Out-String

    foreach ($profile in $profiles) {
        if (-not $profile.Enabled) {
            Write-Output ('[HINWEIS] Firewall deaktiviert: ' + $profile.Name)
        }
    }
}

Invoke-Check 'Erkennungsverlauf' {
    Get-MpThreatDetection |
        Select-Object ThreatID,InitialDetectionTime,ActionSuccess |
        Format-List | Out-String
}

Invoke-Check 'Autostart' {
    Get-CimInstance Win32_StartupCommand |
        Select-Object Name,Command,Location |
        Format-List | Out-String
}

Invoke-Check 'Automatische Dienste' {
    Get-CimInstance Win32_Service |
        Where-Object StartMode -eq 'Auto' |
        Select-Object Name,DisplayName,State |
        Format-Table | Out-String
}

Invoke-Check 'Lokale Datentraeger' {
    Get-CimInstance Win32_LogicalDisk |
        Select-Object DeviceID,DriveType,FileSystem,Size,FreeSpace |
        Format-Table | Out-String
}

Invoke-Check 'Defender Vollscan' {
    Write-Output 'Der Vollscan kann mehrere Stunden dauern.'
    Start-MpScan -ScanType FullScan -ErrorAction Stop
    Write-Output 'Scanbefehl abgeschlossen. Erkennungsverlauf beachten.'
}

Invoke-Check 'Systemintegritaet DISM' {
    dism.exe /Online /Cleanup-Image /ScanHealth
    if ($LASTEXITCODE -ne 0) {
        throw ('DISM Exitcode: ' + $LASTEXITCODE)
    }
}

Invoke-Check 'Systemintegritaet SFC' {
    sfc.exe /verifyonly
    if ($LASTEXITCODE -ne 0) {
        throw ('SFC Exitcode: ' + $LASTEXITCODE)
    }
}

Invoke-Check 'Erkennungsverlauf nach Scan' {
    Get-MpThreatDetection |
        Select-Object ThreatID,InitialDetectionTime,ActionSuccess |
        Format-List | Out-String
}

Write-Output ''
Write-Output '========== ZUSAMMENFASSUNG =========='
Write-Output ('Fehlgeschlagene Pruefschritte: ' + $failed)
Write-Output 'Hinweise und Erkennungen einzeln bewerten.'
Write-Output 'Ein abgeschlossener Scan garantiert kein sauberes System.'
Write-Output 'Bei Betrugsverdacht keine Passwoerter am betroffenen PC eingeben.'

if ($failed -gt 0) {
    exit 2
}
";
}
