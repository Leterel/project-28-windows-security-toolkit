using System;
using System.IO;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.Diagnostics;
using System.Security.Principal;
using System.Text;

namespace WindowsSecurityToolkit;

public sealed class SecurityForm : Form
{
    private readonly TextBox output = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 11)
    };

    private readonly FlowLayoutPanel menu = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        WrapContents = true,
        Padding = new Padding(12)
    };

    public SecurityForm()
    {
        Text = "Windows Security Toolkit - Portable";
        Size = new Size(1100, 800);
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen.WorkingArea;
        AutoScaleMode = AutoScaleMode.Dpi;
        WindowState = FormWindowState.Maximized;
        Font = new Font("Segoe UI", 11);

        Controls.Add(output);
        Controls.Add(menu);

        AddButton("Sicherheitsstatus", () => Run(
            "Get-MpComputerStatus | Select-Object AntivirusEnabled,RealTimeProtectionEnabled,BehaviorMonitorEnabled,IsTamperProtected,DefenderSignaturesOutOfDate,AntivirusSignatureLastUpdated,QuickScanEndTime,FullScanEndTime | Format-List; Get-NetFirewallProfile | Format-Table Name,Enabled"));

        AddButton("Signaturen aktualisieren", () =>
            Run("Update-MpSignature", true));

        AddButton("Schnellscan", () =>
            Run("Start-MpScan -ScanType QuickScan", true));

        AddButton("Vollstaendiger Scan", () =>
            Run("Start-MpScan -ScanType FullScan", true));

        AddButton("USB / Laufwerk scannen", ScanDrive);

        AddButton("Offline-Scan", () =>
            Run("Start-MpWDOScan", true,
                "Der Computer wird neu gestartet. Bitte vorher alle Dateien speichern. Fortfahren?"));

        AddButton("Schutzkonfiguration", () =>
            Run("Get-MpPreference | Select-Object PUAProtection,MAPSReporting,CloudBlockLevel,EnableNetworkProtection,EnableControlledFolderAccess,SubmitSamplesConsent | Format-List"));

        AddButton("Schutz verschaerfen", () =>
            Run("Set-MpPreference -PUAProtection Enabled -CloudBlockLevel High -EnableNetworkProtection Enabled -MAPSReporting Advanced; Set-NetFirewallProfile -Profile Domain,Private,Public -Enabled True; Get-MpPreference | Select-Object PUAProtection,CloudBlockLevel,EnableNetworkProtection,MAPSReporting | Format-List; Get-NetFirewallProfile | Format-Table Name,Enabled",
                true,
                "Defender-Cloudschutz, Netzwerkschutz, PUA-Schutz und Firewall konfigurieren? Cloudschutz verwendet Microsoft-Onlinedienste."));

        AddButton("Ransomware-Schutz", () =>
            Run("Set-MpPreference -EnableControlledFolderAccess Enabled; Get-MpPreference | Select-Object EnableControlledFolderAccess",
                true,
                "Ueberwachten Ordnerzugriff aktivieren? Legitime Programme koennen dadurch blockiert werden."));

        AddButton("Systemintegritaet", () =>
            Run("dism.exe /Online /Cleanup-Image /ScanHealth; if ($LASTEXITCODE -ne 0) { throw 'DISM fehlgeschlagen' }; sfc.exe /verifyonly; if ($LASTEXITCODE -ne 0) { throw 'SFC meldet einen Fehler oder Integritaetsprobleme' }",
                true));

        AddButton("Erkennungsverlauf", () =>
            Run("Get-MpThreatDetection | Select-Object ThreatID,InitialDetectionTime,ActionSuccess | Format-List"));

        AddButton("Windows-Sicherheit", () =>
        {
            Process.Start(new ProcessStartInfo("windowsdefender:")
            {
                UseShellExecute = true
            });
            return Task.CompletedTask;
        });

        AddButton("Bericht speichern", SaveReport);

        output.Text =
            "Windows Security Toolkit - v0.2.0-alpha\r\n" +
            "Bitte eine Funktion auswaehlen.\r\n" +
            "Ein negativer Virenscan garantiert kein schadsoftwarefreies System.\r\n";
    }

    private void AddButton(string label, Func<Task> action)
    {
        var button = new Button
        {
            Text = label,
            Width = 235,
            Height = 55,
            Margin = new Padding(5)
        };

        button.Click += async (_, _) =>
        {
            menu.Enabled = false;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                output.AppendText("\r\nFEHLER: " + ex.Message + "\r\n");
            }
            finally
            {
                menu.Enabled = true;
            }
        };

        menu.Controls.Add(button);
    }

    private static bool IsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity)
            .IsInRole(WindowsBuiltInRole.Administrator);
    }

    private async Task Run(
        string command,
        bool admin = false,
        string? confirmation = null)
    {
        if (confirmation != null &&
            MessageBox.Show(confirmation, "Bestaetigung",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        if (admin && !IsAdmin())
        {
            MessageBox.Show(
                "Bitte das Toolkit schliessen und per Rechtsklick als Administrator starten.",
                "Administratorrechte erforderlich",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        string powershell = Path.Combine(
            Environment.SystemDirectory,
            "WindowsPowerShell", "v1.0", "powershell.exe");

        var start = new ProcessStartInfo(powershell)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        string encoded = Convert.ToBase64String(
            Encoding.Unicode.GetBytes(
                "[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false); $ProgressPreference = 'SilentlyContinue'; $ErrorActionPreference = 'Stop'; try { " + command + " } catch { [Console]::Error.WriteLine($_.ToString()); exit 1 }"));

        start.Arguments =
            "-NoProfile -NonInteractive -EncodedCommand " + encoded;

        output.AppendText(
            $"\r\n[{DateTime.Now:HH:mm:ss}] Vorgang gestartet.\r\n");

        using var process = new Process { StartInfo = start };

        process.OutputDataReceived += (_, e) => Append(e.Data);
        process.ErrorDataReceived += (_, e) => Append(e.Data);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await Task.Run(() => process.WaitForExit());

        output.AppendText(process.ExitCode == 0
            ? "\r\nBefehl erfolgreich beendet. Scanergebnisse ggf. in Windows-Sicherheit pruefen.\r\n"
            : $"\r\nFehlercode: {process.ExitCode}\r\n");
    }

    private void Append(string? line)
    {
        if (line == null || IsDisposed) return;

        BeginInvoke(new Action(() =>
        {
            if (!output.IsDisposed)
                output.AppendText(line + Environment.NewLine);
        }));
    }

    private async Task ScanDrive()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Zu pruefendes Laufwerk oder Verzeichnis auswaehlen",
            ShowNewFolderButton = false
        };

        if (dialog.ShowDialog() != DialogResult.OK) return;

        string path = Path.GetFullPath(dialog.SelectedPath);

        if (!Directory.Exists(path) || path.StartsWith(@"\\"))
            throw new InvalidOperationException("Ungueltiger lokaler Pfad.");

        string escaped = path.Replace("'", "''");

        await Run(
            $"Start-MpScan -ScanType CustomScan -ScanPath '{escaped}'",
            true);
    }

    private Task SaveReport()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "Textdatei (*.txt)|*.txt",
            FileName = $"SecurityReport-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
            File.WriteAllText(dialog.FileName, output.Text, Encoding.UTF8);

        return Task.CompletedTask;
    }
}


