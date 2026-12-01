using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsSecurityToolkit;

public sealed partial class SecurityForm
{
    private readonly TextBox commandInput = new TextBox();
    private readonly Label liveStatus = new Label();

    private bool commandBusy;

    private void InitializeWorkspace(SplitContainer split)
    {
        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        workspace.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        workspace.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 155));

        workspace.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));



        liveStatus.Dock = DockStyle.Fill;
        liveStatus.Font = new Font("Consolas", 11);
        liveStatus.BackColor = Color.White;
        liveStatus.ForeColor = Color.Black;
        liveStatus.Padding = new Padding(12);
        liveStatus.AutoEllipsis = true;

        var commandBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1
        };

        commandBar.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 65));

        commandBar.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        commandBar.ColumnStyles.Add(
            new ColumnStyle(SizeType.Absolute, 100));

        var prompt = new Label
        {
            Text = "wst >",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 11)
        };

        commandInput.Dock = DockStyle.Fill;
        commandInput.Font = new Font("Consolas", 11);
        commandInput.BackColor = Color.White;
        commandInput.ForeColor = Color.Black;

        var execute = new Button
        {
            Text = "Ausführen",
            Dock = DockStyle.Fill
        };

        execute.Click += async (_, _) =>
            await ExecuteWorkspaceCommand();

        commandInput.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
                return;

            e.SuppressKeyPress = true;
            await ExecuteWorkspaceCommand();
        };

        commandBar.Controls.Add(prompt, 0, 0);
        commandBar.Controls.Add(commandInput, 1, 0);
        commandBar.Controls.Add(execute, 2, 0);

        split.Panel2.Controls.Remove(output);

        InitializeDashboard(workspace);
        workspace.Controls.Add(output, 0, 1);
        commandBar.Dock = DockStyle.Bottom;
        commandBar.Height = 38;
        Controls.Add(commandBar);
        commandBar.BringToFront();
        statusBar.BringToFront();

        split.Panel2.Controls.Add(workspace);

        status.TextChanged += (_, _) => RefreshLiveStatus();
        elapsed.TextChanged += (_, _) => RefreshLiveStatus();

        RefreshLiveStatus();
    }

    private void RefreshLiveStatus()
    {
        liveStatus.Text =
            "Status: " + status.Text + "\r\n" +
            "Laufzeit: " + elapsed.Text + "\r\n" +
            "Fortschritt: " +
                (progress.Style == ProgressBarStyle.Marquee
                    ? "Unbekannt"
                    : progress.Value + " %") + "\r\n" +
            "ETA: " +
                (progress.Style == ProgressBarStyle.Marquee
                    ? "Unbekannt"
                    : "-");
    }

    private async Task ExecuteWorkspaceCommand()
    {
        string command = commandInput.Text.Trim().ToLowerInvariant();

        if (command.Length == 0)
            return;

        commandInput.Clear();

        if (command.StartsWith("wst "))
            command = command.Substring(4).Trim();

        if (commandBusy || !menu.Enabled)
        {
            output.AppendText(
                "\r\nEin Vorgang läuft bereits.\r\n");
            return;
        }

        output.AppendText("\r\nwst > " + command + "\r\n");

        commandBusy = true;
        menu.Enabled = false;

        try
        {
            switch (command)
            {
                case "help":
                    output.AppendText(
                        "Verfügbare Befehle:\r\n" +
                        "  help\r\n" +
                        "  status\r\n" +
                        "  system-info\r\n" +
                        "  scan max\r\n" + "  export json\r\n" + "  scan quick\r\n" +
                        "  scan full\r\n" +
                        "  update-signatures\r\n" +
                        "  integrity\r\n" +
                        "  export txt\r\n" +
                        "  clear\r\n");
                    break;

                case "status":
                    await Run(
                        "Get-MpComputerStatus | Select-Object " +
                        "AntivirusEnabled,RealTimeProtectionEnabled," +
                        "IsTamperProtected,AntivirusSignatureLastUpdated," +
                        "QuickScanEndTime,FullScanEndTime | Format-List; " +
                        "Get-NetFirewallProfile | Format-Table Name,Enabled");
                    break;

                case "system-info":
                    await Run(
                        "Get-CimInstance Win32_OperatingSystem | " +
                        "Select-Object Caption,Version,BuildNumber,OSArchitecture | Format-List; " +
                        "Get-CimInstance Win32_Processor | " +
                        "Select-Object Name,NumberOfCores,NumberOfLogicalProcessors | Format-List; " +
                        "Get-CimInstance Win32_ComputerSystem | " +
                        "Select-Object Manufacturer,Model,TotalPhysicalMemory | Format-List");
                    break;

                case "scan max":
                    await Run(SecurityAudit.Command, true,
                        "Umfassende Sicherheitsprüfung starten?");
                    break;

                case "export json":
                    await SaveReport();
                    break;

                case "scan quick":
                    await Run("Start-MpScan -ScanType QuickScan", true);
                    break;

                case "scan full":
                    await Run("Start-MpScan -ScanType FullScan", true);
                    break;

                case "update-signatures":
                    await Run("Update-MpSignature", true);
                    break;

                case "integrity":
                    await Run(
                        "dism.exe /Online /Cleanup-Image /ScanHealth; " +
                        "if ($LASTEXITCODE -ne 0) { throw 'DISM fehlgeschlagen' }; " +
                        "sfc.exe /verifyonly; " +
                        "if ($LASTEXITCODE -ne 0) { throw 'SFC meldet einen Fehler' }",
                        true);
                    break;

                case "export txt":
                    await SaveReport();
                    break;

                case "clear":
                    output.Clear();
                    break;

                default:
                    output.AppendText(
                        "Unbekannter Befehl. Bitte help eingeben.\r\n");
                    break;
            }
        }
        catch (Exception ex)
        {
            output.AppendText("\r\nFEHLER: " + ex.Message + "\r\n");
        }
        finally
        {
            commandBusy = false;
            menu.Enabled = true;
            RefreshLiveStatus();
        }
    }
}



