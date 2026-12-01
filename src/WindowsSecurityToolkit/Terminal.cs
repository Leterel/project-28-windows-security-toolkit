using System;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Principal;

namespace WindowsSecurityToolkit;

internal static class Terminal
{
    private const string Status =
        "Get-MpComputerStatus | Format-List; " +
        "Get-NetFirewallProfile | Format-Table Name,Enabled";

    private const string SystemInfo =
        "Get-CimInstance Win32_OperatingSystem | " +
        "Select-Object Caption,Version,BuildNumber,OSArchitecture | Format-List; " +
        "Get-CimInstance Win32_Processor | " +
        "Select-Object Name,NumberOfCores,NumberOfLogicalProcessors | Format-List; " +
        "Get-CimInstance Win32_ComputerSystem | " +
        "Select-Object Manufacturer,Model,TotalPhysicalMemory | Format-List";

    private static bool IsAdmin()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity)
            .IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static async Task<int> Execute(string command, bool ascii)
    {
        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine("Start: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        Console.WriteLine("Fortschritt: unbekannt | ETA: unbekannt");
        Console.WriteLine("========================================");

        TaskResult result = await TaskEngine.RunAsync(
            command,
            line => Console.WriteLine(
                ascii ? TaskEngine.ToAscii(line) : line));

        if (!string.IsNullOrWhiteSpace(result.Errors))
            Console.Error.WriteLine(ascii
                ? TaskEngine.ToAscii(result.Errors)
                : result.Errors);

        Console.WriteLine("========================================");
        Console.WriteLine("Start:    " + result.Started);
        Console.WriteLine("Ende:     " + result.Finished);
        Console.WriteLine("Laufzeit: " + result.Duration);
        Console.WriteLine("Exitcode: " + result.ExitCode);
        Console.WriteLine("========================================");

        return result.ExitCode;
    }

    private static void Help()
    {
        Console.WriteLine(
            "Windows Security Toolkit\n" +
            "========================================\n" +
            "--help                Hilfe\n" +
            "--version             Version\n" +
            "--tui                 Terminal-Menü\n" +
            "--status              Sicherheitsstatus\n" +
            "--system-info         Systeminformationen\n" +
            "--scan max            Umfassende Sicherheitsprüfung\n" + "--scan quick          Schnellscan\n" +
            "--scan full           Vollständiger Scan\n" +
            "--update-signatures   Signaturen aktualisieren\n" +
            "--ascii               ASCII-Fallback\n");
    }

    public static async Task<int> RunAsync(string[] args)
    {
        bool ascii = args.Contains("--ascii");
        args = args.Where(a => a != "--ascii").ToArray();

        if (args.Length == 0)
        {
            Help();
            return 0;
        }

        switch (args[0])
        {
            case "--help":
                Help();
                return 0;

            case "--version":
                Console.WriteLine(
                    typeof(Terminal).Assembly.GetName().Version);
                return 0;

            case "--status":
                return await Execute(Status, ascii);

            case "--system-info":
                return await Execute(SystemInfo, ascii);

            case "--scan":
                if (!IsAdmin())
                {
                    Console.Error.WriteLine(
                        "Administratorrechte erforderlich.");
                    return 1;
                }

                if (args.Length != 2)
                    return 2;

                if (args[1] == "max")
                    return await Execute(SecurityAudit.Command, ascii);

                if (args[1] == "quick")
                    return await Execute(
                        "Start-MpScan -ScanType QuickScan", ascii);

                if (args[1] == "full")
                    return await Execute(
                        "Start-MpScan -ScanType FullScan", ascii);

                return 2;

            case "--update-signatures":
                if (!IsAdmin())
                {
                    Console.Error.WriteLine(
                        "Administratorrechte erforderlich.");
                    return 1;
                }

                return await Execute("Update-MpSignature", ascii);

            case "--tui":
                while (true)
                {
                    Console.WriteLine();
                    Console.WriteLine("========================================");
                    Console.WriteLine("WINDOWS SECURITY TOOLKIT / TUI");
                    Console.WriteLine("========================================");
                    Console.WriteLine("1  Sicherheitsstatus");
                    Console.WriteLine("2  Systeminformationen");
                    Console.WriteLine("3  Schnellscan");
                    Console.WriteLine("4  Vollständiger Scan");
                    Console.WriteLine("5  Signaturen aktualisieren");
                    Console.WriteLine("6  Umfassende Sicherheitsprüfung"); Console.WriteLine("0  Beenden");
                    Console.Write("Auswahl: ");

                    switch (Console.ReadLine())
                    {
                        case "1":
                            await Execute(Status, ascii);
                            break;
                        case "2":
                            await Execute(SystemInfo, ascii);
                            break;
                        case "3":
                            await RunAsync(new[] { "--scan", "quick" });
                            break;
                        case "4":
                            await RunAsync(new[] { "--scan", "full" });
                            break;
                        case "5":
                            await RunAsync(new[] { "--update-signatures" });
                            break;
                        case "6":
                            await RunAsync(new[] { "--scan", "max" });
                            break;

                        case "0":
                        case null:
                            return 0;
                        default:
                            Console.WriteLine("Ungültige Auswahl.");
                            break;
                    }
                }

            default:
                Help();
                return 2;
        }
    }
}


