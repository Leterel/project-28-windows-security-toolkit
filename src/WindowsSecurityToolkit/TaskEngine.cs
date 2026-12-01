using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Xml;

namespace WindowsSecurityToolkit;

public sealed class TaskResult
{
    public DateTime Started { get; set; }
    public DateTime Finished { get; set; }
    public int ExitCode { get; set; }
    public string Output { get; set; } = "";
    public string Errors { get; set; } = "";

    public TimeSpan Duration => Finished - Started;
    public bool Success => ExitCode == 0;
}

public static class TaskEngine
{
    public static string ToAscii(string value)
    {
        return value
            .Replace("ä", "ae")
            .Replace("ö", "oe")
            .Replace("ü", "ue")
            .Replace("Ä", "Ae")
            .Replace("Ö", "Oe")
            .Replace("Ü", "Ue")
            .Replace("ß", "ss")
            .Replace("ẞ", "SS");
    }

    private static string CleanError(string value)
    {
        if (!value.Contains("#< CLIXML"))
            return value;

        int start = value.IndexOf("<Objs", StringComparison.Ordinal);
        int end = value.LastIndexOf("</Objs>", StringComparison.Ordinal);

        if (start < 0 || end < start)
            return value;

        try
        {
            var document = new XmlDocument();
            document.XmlResolver = null;
            document.LoadXml(value.Substring(start, end - start + 7));

            var result = new StringBuilder();

            foreach (XmlNode node in document.DocumentElement!.ChildNodes)
            {
                string stream = node.Attributes?["S"]?.Value ?? "";

                if (stream == "progress")
                    continue;

                result.AppendLine(node.InnerText);
            }

            return result.ToString()
                + value.Substring(end + 7);
        }
        catch (XmlException)
        {
            return value;
        }
    }

    private static async Task<string> ReadOutputAsync(
        StreamReader reader,
        Action<string>? onOutput)
    {
        var buffer = new StringBuilder();

        string? line;

        while ((line = await reader.ReadLineAsync()
            .ConfigureAwait(false)) != null)
        {
            buffer.AppendLine(line);
            onOutput?.Invoke(line);
        }

        return buffer.ToString();
    }

    public static async Task<TaskResult> RunAsync(string command, Action<string>? onOutput = null)
    {
        var result = new TaskResult
        {
            Started = DateTime.Now
        };

        string executable = Path.Combine(
            Environment.SystemDirectory,
            "WindowsPowerShell",
            "v1.0",
            "powershell.exe");

        string script =
            "$ProgressPreference = 'SilentlyContinue'; " +
            "$ErrorActionPreference = 'Stop'; " +
            "[Console]::OutputEncoding = " +
            "[System.Text.UTF8Encoding]::new($false); " +
            "try { " + command +
            " } catch { [Console]::Error.WriteLine($_.ToString()); exit 1 }";

        string encoded = Convert.ToBase64String(
            Encoding.Unicode.GetBytes(script));

        var info = new ProcessStartInfo(executable)
        {
            Arguments =
                "-NoLogo -NoProfile -NonInteractive " +
                "-OutputFormat Text -EncodedCommand " + encoded,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using (var process = new Process { StartInfo = info })
        {
            process.Start();

            var stdout = ReadOutputAsync(process.StandardOutput, onOutput);
            var stderr = process.StandardError.ReadToEndAsync();

            await Task.WhenAll(stdout, stderr);
            await Task.Run(() => process.WaitForExit());

            result.Output = await stdout;
            result.Errors = CleanError(await stderr);
            result.ExitCode = process.ExitCode;
            result.Finished = DateTime.Now;
        }

        return result;
    }
}

