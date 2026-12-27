using System.Diagnostics;
using System.Text;

namespace XmlFormatter.Tests;

/// <summary>Runs the built CLI in its own process and exchanges raw UTF-8 bytes with it.</summary>
internal static class CommandLineProcess
{
    private const int TimeoutMilliseconds = 60_000;

    public static async Task<byte[]> RunAsync(string json, int codePage)
    {
        using var process = Process.Start(CreateStartInfo(codePage))!;
        using var timeout = new CancellationTokenSource(TimeoutMilliseconds);
        using var output = new MemoryStream();

        try
        {
            var readOutput = process.StandardOutput.BaseStream.CopyToAsync(output, timeout.Token);
            var readError = process.StandardError.ReadToEndAsync(timeout.Token);

            await process.StandardInput.BaseStream.WriteAsync(Encoding.UTF8.GetBytes(json), timeout.Token);
            process.StandardInput.Close();

            await readOutput;
            var error = await readError;
            await process.WaitForExitAsync(timeout.Token);

            Assert.True(process.ExitCode is 0, error);
        }
        finally
        {
            if (process.HasExited is false)
            {
                process.Kill(entireProcessTree: true);
            }
        }

        return output.ToArray();
    }

    private static ProcessStartInfo CreateStartInfo(int codePage)
    {
        // CreateNoWindow gives the child a console of its own, so chcp cannot reach the developer's terminal.
        var startInfo = new ProcessStartInfo
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        if (OperatingSystem.IsWindows())
        {
            startInfo.FileName = "cmd.exe";
            startInfo.Arguments = $"/d /s /c \"chcp {codePage} >nul && dotnet \"{TestPaths.CommandLineDll}\"\"";
        }
        else
        {
            // Unix has no console code page; .NET takes the console encoding from the locale's charset.
            startInfo.FileName = "dotnet";
            startInfo.ArgumentList.Add(TestPaths.CommandLineDll);
            startInfo.Environment["LC_ALL"] = codePage is 65001 ? "en_US.UTF-8" : "en_US.ISO-8859-1";
        }

        return startInfo;
    }
}
