#:property TargetFramework=net10.0

using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace RenPyTranslator.Tools;

public static class PublishTool
{
    private record PublishTarget(string Name, string Rid, string SelfContainedArg);

    private static readonly PublishTarget[] Targets =
    [
        new("win-x64-standalone", "win-x64",   "--self-contained"),
        new("win-x64-net10",      "win-x64",   "--no-self-contained"),
        new("linux-x64",          "linux-x64", "--self-contained"),
        new("osx-arm64",          "osx-arm64", "--self-contained"),
        new("osx-x64",            "osx-x64",   "--self-contained")
    ];

    public static int Main()
    {
        if (!File.Exists("RenPyTranslator.csproj") && File.Exists("../RenPyTranslator.csproj"))
        {
            Directory.SetCurrentDirectory("..");
        }
        else if (!File.Exists("RenPyTranslator.csproj"))
        {
            Console.Error.WriteLine("Error: RenPyTranslator.csproj not found in current or parent directory.");
            return 1;
        }

        var csproj = XDocument.Load("RenPyTranslator.csproj");
        var rawVersion = csproj.Descendants("Version").First().Value;
        var version = rawVersion.Split('-')[0];

        const string publishDir = "publish";
        if (Directory.Exists(publishDir))
        {
            Directory.Delete(publishDir, recursive: true);
        }

        foreach (var target in Targets)
        {
            Console.WriteLine($"Publishing {target.Name}...");

            var exitCode = RunPublish(target, publishDir);
            if (exitCode != 0)
            {
                return exitCode;
            }
        }

        foreach (var pdb in Directory.EnumerateFiles(publishDir, "*.pdb", SearchOption.AllDirectories))
        {
            File.Delete(pdb);
        }

        Console.WriteLine("Packaging archives...");

        var hashLines = new string[Targets.Length];
        for (var i = 0; i < Targets.Length; i++)
        {
            var target = Targets[i];

            var sourceDir = Path.Combine(publishDir, target.Name);
            var zipName = $"RenPyTranslator-v{version}-{target.Name}.zip";
            var zipPath = Path.Combine(publishDir, zipName);

            ZipFile.CreateFromDirectory(
                sourceDir, zipPath,
                CompressionLevel.Optimal,
                includeBaseDirectory: false);

            hashLines[i] = $"{ComputeSha256(zipPath)}  {zipName}";
        }

        File.WriteAllLines(Path.Combine(publishDir, "SHA256SUMS.txt"), hashLines);
        Console.WriteLine($"Done: v{version}");
        return 0;
    }

    private static int RunPublish(PublishTarget target, string publishDir)
    {
        var outDir = Path.Combine(publishDir, target.Name);
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            ArgumentList =
            {
                "publish",
                "RenPyTranslator.csproj",
                "-c", "Release",
                "-r", target.Rid,
                target.SelfContainedArg,
                "-p:PublishSingleFile=true",
                "-p:IncludeNativeLibrariesForSelfExtract=true",
                "-p:DebugType=None",
                "-o", outDir
            }
        };

        using var process = Process.Start(startInfo)!;
        process.WaitForExit();
        return process.ExitCode;
    }

    private static string ComputeSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }
}
