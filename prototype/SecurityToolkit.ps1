# Windows 11 / Windows PowerShell 5.1
$ErrorActionPreference = 'Stop'
function Confirm-Action($message) { (Read-Host "$message (JA zum Bestaetigen)") -ceq 'JA' }
function Protect {
    if (-not (Confirm-Action 'Defender-Schutz verschaerfen?')) { return }
    $settings = @{
        DisableRealtimeMonitoring = $false
        DisableBehaviorMonitoring = $false
        DisableIOAVProtection = $false
        DisableScriptScanning = $false
        DisableArchiveScanning = $false
        DisableRemovableDriveScanning = $false
        PUAProtection = 'Enabled'
        MAPSReporting = 'Advanced'
        CloudBlockLevel = 'High'
        EnableNetworkProtection = 'Enabled'
    }
    foreach ($key in $settings.Keys) {
        try { $p = @{}; $p[$key] = $settings[$key]; Set-MpPreference @p; Write-Host "$key : angefordert" }
        catch { Write-Warning "$key : $_" }
    }
    try { Set-NetFirewallProfile -Profile Domain,Private,Public -Enabled True } catch { Write-Warning $_ }
    if (Confirm-Action 'Automatische Uebermittlung sicherer Dateiproben an Microsoft erlauben?') { Set-MpPreference -SubmitSamplesConsent SendSafeSamples }
    if (Confirm-Action 'Ueberwachten Ordnerzugriff aktivieren? Kann legitime Programme blockieren.') { Set-MpPreference -EnableControlledFolderAccess Enabled }
    Get-MpComputerStatus | Format-List AntivirusEnabled,RealTimeProtectionEnabled,BehaviorMonitorEnabled,IoavProtectionEnabled,IsTamperProtected
    Get-MpPreference | Select-Object -Property @($settings.Keys) | Format-List
    Get-NetFirewallProfile | Format-Table Name,Enabled
}
do {
    Write-Host "`nWINDOWS 11 SECURITY TOOLKIT`n1 Status`n2 Schutz verschaerfen`n3 Schnellscan`n4 Vollscan`n5 Laufwerk scannen`n6 Offline-Scan (Neustart)`n7 Systemintegritaet (nur Pruefung)`n8 Erkennungsverlauf`n0 Ende"
    $choice = Read-Host 'Auswahl'
    try {
        switch ($choice) {
            '1' { Get-MpComputerStatus | Format-List; Get-NetFirewallProfile | Format-Table Name,Enabled }
            '2' { Protect }
            '3' { Update-MpSignature; Start-MpScan -ScanType QuickScan }
            '4' { Update-MpSignature; Start-MpScan -ScanType FullScan }
            '5' { Get-PSDrive -PSProvider FileSystem | Format-Table Name,Root; $drive = Read-Host 'Laufwerksbuchstabe (z.B. E)'; if ($drive -notmatch '^[A-Za-z]$') { throw 'Ungueltiger Buchstabe' }; $path = "${drive}:\"; if (-not (Test-Path -LiteralPath $path)) { throw 'Laufwerk nicht gefunden' }; Update-MpSignature; Start-MpScan -ScanType CustomScan -ScanPath $path }
            '6' { if (Confirm-Action 'Alle Dateien speichern. Offline-Scan startet den PC neu. Fortfahren?') { Start-MpWDOScan } }
            '7' { dism.exe /Online /Cleanup-Image /ScanHealth; sfc.exe /verifyonly }
            '8' { Get-MpThreatDetection | Format-List }
            '0' { break }
            default { Write-Warning 'Ungueltige Auswahl' }
        }
    } catch { Write-Warning $_ }
} while ($choice -ne '0')
