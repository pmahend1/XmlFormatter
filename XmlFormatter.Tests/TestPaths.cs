using System.Runtime.CompilerServices;

namespace XmlFormatter.Tests;

/// <summary>Resolves paths from the source file, so tests read the real fixtures.</summary>
internal static class TestPaths
{
    private static string ProjectDir { get; } = GetProjectDir();

    private static string RepoRoot { get; } = Path.GetFullPath(Path.Combine(ProjectDir, ".."));

    public static string FixtureDir { get; } = Path.Combine(RepoRoot, "Sample");

    public static string BaselineDir { get; } = Path.Combine(ProjectDir, "Baseline");

    /// <summary>The CLI built with the same configuration and target framework as this test run.</summary>
    public static string CommandLineDll { get; } = GetCommandLineDll();

    /// <summary>Sample/*.xml, excluding the Formatted_* output the Sample program writes.</summary>
    public static List<string> Fixtures() =>
        Directory.GetFiles(FixtureDir, "*.xml")
                 .Where(path => !Path.GetFileName(path).StartsWith("Formatted_", StringComparison.Ordinal))
                 .OrderBy(path => path, StringComparer.Ordinal)
                 .ToList();

    private static string GetCommandLineDll()
    {
        var frameworkDir = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        return Path.Combine(RepoRoot, "XmlFormatter.CommandLine", "bin", frameworkDir.Parent!.Name,
                            frameworkDir.Name, "XmlFormatter.CommandLine.dll");
    }

    private static string GetProjectDir([CallerFilePath] string thisFile = "") =>
        Path.GetDirectoryName(thisFile)!;
}
