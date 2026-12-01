using System;
using System.IO;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

using System.Diagnostics;
using System.Security.Principal;
using System.Text;

namespace WindowsSecurityToolkit;

public sealed partial class SecurityForm : Form
{
    private readonly TextBox output = new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        BackColor = Color.White,
        ForeColor = Color.Black,
        WordWrap = false,
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 11)
    };

    private readonly FlowLayoutPanel menu = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        WrapContents = false,
        FlowDirection = FlowDirection.TopDown,
        AutoScroll = true,
        Padding = new Padding(12)
    };

    private DateTime clockStart;
    private readonly StatusStrip statusBar = new StatusStrip();
    private readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
    private readonly ToolStripStatusLabel elapsed = new ToolStripStatusLabel();
    private readonly ToolStripProgressBar progress = new ToolStripProgressBar();
    private readonly System.Windows.Forms.Timer clock =
        new System.Windows.Forms.Timer();

    public SecurityForm()
    {
        Text = "Windows Security Toolkit 1.0.0 - Portable";
        Size = new Size(1100, 800);
        MinimumSize = Size.Empty;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen.WorkingArea;
        AutoScaleMode = AutoScaleMode.Dpi;
        WindowManager.Initialize(this);
        Font = new Font("Segoe UI", 11);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 6
        };

        split.Panel1.Controls.Add(menu);
        split.Panel2.Controls.Add(output);
        zoomViewport = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White
        };

        zoomSurface = split;
        split.Dock = DockStyle.None;
        split.Location = Point.Empty;

        zoomViewport.Controls.Add(split);
        Controls.Add(zoomViewport);

        zoomViewport.SizeChanged += (_, _) =>
            UpdateZoomSurface();

        menu.SizeChanged += (_, _) =>
        {
            int width = Math.Max(100,
                menu.ClientSize.Width - menu.Padding.Horizontal
                - SystemInformation.VerticalScrollBarWidth - 12);

            foreach (Control control in menu.Controls)
                control.Width = width;
        };

        Shown += (_, _) =>
        {
            split.Panel1MinSize = 0;
            split.Panel2MinSize = 0;
            split.SplitterDistance = Math.Max(0, Math.Min(360, split.Width / 3));
        };

        statusBar.Items.Add(status);
        statusBar.Items.Add(elapsed);
        statusBar.Items.Add(progress);
        status.Visible = false;
        elapsed.Visible = false;
        progress.Visible = false;

        status.Spring = true;
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.Text = "Bereit";
        elapsed.Text = "00:00:00";
        progress.Minimum = 0;
        progress.Maximum = 100;
        progress.Width = 180;

        

        clock.Interval = 1000;
        clock.Tick += (_, _) =>
        {
            elapsed.Text = (DateTime.Now - clockStart)
                .ToString(@"hh\:mm\:ss");
        };

        Controls.Add(statusBar);
        InitializeWorkspace(split);


        AddCategory("01 / SICHERHEIT");

        AddButton("Umfassende Sicherheitsprüfung", () =>
            Run(SecurityAudit.Command, true,
                "Der vollständige Scan kann mehrere Stunden dauern. Prüfung starten?"));
        AddButton("Sicherheitsstatus", () => Run(
            "Get-MpComputerStatus | Select-Object AntivirusEnabled,RealTimeProtectionEnabled,BehaviorMonitorEnabled,IsTamperProtected,DefenderSignaturesOutOfDate,AntivirusSignatureLastUpdated,QuickScanEndTime,FullScanEndTime | Format-List; Get-NetFirewallProfile | Format-Table Name,Enabled"));

        AddCategory("02 / DEFENDER");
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

        AddCategory("03 / PRAEVENTION");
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

        AddCategory("04 / SYSTEMINTEGRITAET");
        AddButton("Systemintegritaet", () =>
            Run("dism.exe /Online /Cleanup-Image /ScanHealth; if ($LASTEXITCODE -ne 0) { throw 'DISM fehlgeschlagen' }; sfc.exe /verifyonly; if ($LASTEXITCODE -ne 0) { throw 'SFC meldet einen Fehler oder Integritaetsprobleme' }",
                true));

        AddCategory("05 / DIAGNOSTIK");
        AddButton("Erkennungsverlauf", () =>
            Run("Get-MpThreatDetection | Select-Object ThreatID,InitialDetectionTime,ActionSuccess | Format-List"));

        AddCategory("06 / WINDOWS");
        AddButton("Windows-Sicherheit", () =>
        {
            Process.Start(new ProcessStartInfo("windowsdefender:")
            {
                UseShellExecute = true
            });
            return Task.CompletedTask;
        });

        AddCategory("07 / DOKUMENTATION");
        AddButton("Bericht speichern", SaveReport);
        InitializeZoom();

        output.Text =
            "Windows Security Toolkit - v1.0.0\r\n" +
            "Bitte eine Sicherheitsprüfung auswählen.\r\n" +
            "Ein negativer Virenscan garantiert kein schadsoftwarefreies System.\r\n";
    }

    private void AddCategory(string name)
    {
        menu.Controls.Add(new Label
        {
            Text = name,
            Width = 235,
            Height = 35,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(5, 12, 5, 4)
        });

        menu.Controls.Add(new Panel
        {
            Width = 235,
            Height = 1,
            BackColor = SystemColors.ControlDark
        });
    }

    private void AddButton(string label, Func<Task> action)
    {
        var button = new Button
        {
            Text = label,
            Width = 235,
            Height = 42,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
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

        DateTime started = DateTime.Now;

        progress.Style = ProgressBarStyle.Marquee;
        progress.MarqueeAnimationSpeed = 30;

        status.Text = "Vorgang läuft";

        output.AppendText(
            "\r\n========================================\r\n" +
            "Start: " + started.ToString("yyyy-MM-dd HH:mm:ss") +
            "\r\n========================================\r\n");

        clockStart = DateTime.Now;
        elapsed.Text = "00:00:00";
        clock.Start();

        try
        {
            TaskResult result = await TaskEngine.RunAsync(
                command,
                line =>
                {
                    if (IsDisposed || !IsHandleCreated)
                        return;

                    BeginInvoke(new Action(() =>
                    {
                        if (!output.IsDisposed)
                            output.AppendText(line + "\r\n");
                    }));
                });

            if (!string.IsNullOrWhiteSpace(result.Errors))
                output.AppendText(
                    "\r\nMeldungen:\r\n" +
                    result.Errors);

            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = result.Success ? 100 : 0;

            status.Text = result.Success
                ? "Vorgang abgeschlossen"
                : "Vorgang mit Fehler beendet";

            output.AppendText(
                "\r\n========================================\r\n" +
                "Start:    " + result.Started.ToString("HH:mm:ss") +
                "\r\nEnde:     " + result.Finished.ToString("HH:mm:ss") +
                "\r\nLaufzeit: " + result.Duration.ToString(@"hh\:mm\:ss") +
                "\r\nExitcode: " + result.ExitCode +
                "\r\nErgebnis: " +
                (result.Success ? "Befehl abgeschlossen" : "Fehler") +
                "\r\n========================================\r\n");
        }
        finally
        {
            clock.Stop();
            progress.Style = ProgressBarStyle.Blocks;
        }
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
            Filter = "Textdatei (*.txt)|*.txt|JSON-Bericht (*.json)|*.json",
            FileName = $"SecurityReport-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
            {
                if (dialog.FilterIndex == 2)
                {
                    var serializer =
                        new System.Web.Script.Serialization.JavaScriptSerializer();

                    serializer.MaxJsonLength = int.MaxValue;

                    string json = serializer.Serialize(new
                    {
                        toolkit = "Windows Security Toolkit",
                        version = "1.0.0",
                        created = DateTime.UtcNow.ToString("o"),
                        report = output.Text
                    });

                    File.WriteAllText(dialog.FileName, json, Encoding.UTF8);
                }
                else
                {
                    File.WriteAllText(dialog.FileName, output.Text, Encoding.UTF8);
                }
            }

        return Task.CompletedTask;
    }
}













