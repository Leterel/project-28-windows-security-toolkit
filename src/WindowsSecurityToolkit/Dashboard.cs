using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsSecurityToolkit;

public sealed partial class SecurityForm
{
    private readonly TextBox hardwareInfo = new TextBox();
    private readonly TextBox softwareInfo = new TextBox();
    private readonly TextBox osInfo = new TextBox();

    private bool dashboardInitialized;

    private Control CreateDashboardPanel(
        string heading,
        Control content)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            ForeColor = Color.Black,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(3)
        };

        panel.ColumnStyles.Add(
            new ColumnStyle(SizeType.Percent, 100));

        panel.RowStyles.Add(
            new RowStyle(SizeType.Absolute, 28));

        panel.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        var title = new Label
        {
            Text = heading,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        };

        content.Dock = DockStyle.Fill;

        panel.Controls.Add(title, 0, 0);
        panel.Controls.Add(content, 0, 1);

        return panel;
    }

    private void ConfigureDashboardText(TextBox box)
    {
        box.Multiline = true;
        box.ReadOnly = true;
        box.WordWrap = false;
        box.ScrollBars = ScrollBars.Both;
        box.BorderStyle = BorderStyle.None;
        box.BackColor = Color.White;
        box.ForeColor = Color.Black;
        box.Font = new Font("Consolas", 10);
        box.Text = "Wird ermittelt...";
    }

    private void InitializeDashboard(
        TableLayoutPanel workspace)
    {
        if (dashboardInitialized)
            return;

        dashboardInitialized = true;

        ConfigureDashboardText(hardwareInfo);
        ConfigureDashboardText(softwareInfo);
        ConfigureDashboardText(osInfo);

        var dashboard = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        for (int i = 0; i < 4; i++)
        {
            dashboard.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 25));
        }

        dashboard.RowStyles.Add(
            new RowStyle(SizeType.Percent, 100));

        liveStatus.Padding = new Padding(8);
        liveStatus.Font = new Font("Consolas", 10);

        dashboard.Controls.Add(
            CreateDashboardPanel(
                "01 / TUI STATUS", liveStatus), 0, 0);

        dashboard.Controls.Add(
            CreateDashboardPanel(
                "02 / HARDWARE", hardwareInfo), 1, 0);

        dashboard.Controls.Add(
            CreateDashboardPanel(
                "03 / SOFTWARE", softwareInfo), 2, 0);

        dashboard.Controls.Add(
            CreateDashboardPanel(
                "04 / BETRIEBSSYSTEM", osInfo), 3, 0);

        var scrollHost = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White
        };

        dashboard.MinimumSize = new Size(960, 0);

        scrollHost.Controls.Add(dashboard);

        workspace.RowStyles[0].Height = 210;

        workspace.Controls.Add(scrollHost, 0, 0);

        Shown += async (_, _) =>
            await RefreshSystemDashboard();
    }

    private async Task LoadDashboardData(
        TextBox target,
        string command)
    {
        try
        {
            TaskResult result =
                await TaskEngine.RunAsync(command);

            if (IsDisposed || target.IsDisposed)
                return;

            string text = result.Output.Trim();

            if (!string.IsNullOrWhiteSpace(result.Errors))
            {
                text += "\r\n" + result.Errors.Trim();
            }

            target.Text = string.IsNullOrWhiteSpace(text)
                ? "Keine Informationen verfügbar."
                : text;

            if (!result.Success)
            {
                target.AppendText(
                    "\r\nAbfrage teilweise fehlgeschlagen.");
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !target.IsDisposed)
            {
                target.Text =
                    "Nicht verfügbar:\r\n" + ex.Message;
            }
        }
    }

    private async Task RefreshSystemDashboard()
    {
        string hardwareCommand =
            "$cpu = Get-CimInstance Win32_Processor; " +
            "$pc = Get-CimInstance Win32_ComputerSystem; " +
            "$gpu = Get-CimInstance Win32_VideoController; " +
            "$disks = @(Get-CimInstance Win32_DiskDrive); " +
            "$cpu | ForEach-Object { " +
            "'CPU: ' + $_.Name; " +
            "'Kerne: ' + $_.NumberOfCores; " +
            "'Threads: ' + $_.NumberOfLogicalProcessors }; " +
            "'RAM: ' + [math]::Round($pc.TotalPhysicalMemory / 1GB, 1) + ' GiB'; " +
            "$gpu | ForEach-Object { 'GPU: ' + $_.Name }; " +
            "'Datentraeger: ' + $disks.Count; " +
            "'Hersteller: ' + $pc.Manufacturer; " +
            "'Modell: ' + $pc.Model";

        string softwareCommand =
            "'PowerShell: ' + $PSVersionTable.PSVersion; " +
            "try { " +
            "$d = Get-MpComputerStatus -ErrorAction Stop; " +
            "'Defender: ' + $d.AntivirusEnabled; " +
            "'Echtzeitschutz: ' + $d.RealTimeProtectionEnabled; " +
            "'Plattform: ' + $d.AMProductVersion; " +
            "'Signaturen: ' + $d.AntivirusSignatureVersion; " +
            "'Signaturalter: ' + $d.AntivirusSignatureAge + ' Tage' " +
            "} catch { 'Defender: Nicht verfuegbar' }; " +
            "try { Get-NetFirewallProfile | ForEach-Object { " +
            "'Firewall ' + $_.Name + ': ' + $_.Enabled } " +
            "} catch { 'Firewall: Unbekannt' }; " +
            "$f = Get-ItemProperty " +
            "'HKLM:\\SOFTWARE\\Microsoft\\NET Framework Setup\\NDP\\v4\\Full' " +
            "-ErrorAction SilentlyContinue; " +
            "if ($f) { '.NET Framework: ' + $f.Version }";

        string osCommand =
            "$os = Get-CimInstance Win32_OperatingSystem; " +
            "$cv = Get-ItemProperty " +
            "'HKLM:\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion'; " +
            "$os.Caption; " +
            "'Version: ' + $os.Version; " +
            "'Release: ' + $(if ($cv.DisplayVersion) " +
            "{ $cv.DisplayVersion } else { $cv.ReleaseId }); " +
            "'Build: ' + $os.BuildNumber + '.' + $cv.UBR; " +
            "'Architektur: ' + $os.OSArchitecture; " +
            "'Prozessorarchitektur: ' + $env:PROCESSOR_ARCHITECTURE";

        await Task.WhenAll(
            LoadDashboardData(hardwareInfo, hardwareCommand),
            LoadDashboardData(softwareInfo, softwareCommand),
            LoadDashboardData(osInfo, osCommand));

        if (IsDisposed)
            return;

        Rectangle screen = Screen.PrimaryScreen.Bounds;

        osInfo.AppendText(
            "\r\nMonitore: " + Screen.AllScreens.Length +
            "\r\nPrimär: " + screen.Width + " x " + screen.Height);

        using (Graphics graphics = CreateGraphics())
        {
            osInfo.AppendText(
                "\r\nDPI: " + Math.Round(graphics.DpiX));
        }

        softwareInfo.AppendText(
            "\r\nRechte: " +
            (IsAdmin()
                ? "Administrator"
                : "Standardbenutzer"));
    }
}
