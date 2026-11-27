using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Batch-mode builds for the coursework measurements.
///   -executeMethod CourseworkBuild.Release      -> Builds/&lt;label&gt;/Release/Battleship.exe
///   -executeMethod CourseworkBuild.Development  -> Builds/&lt;label&gt;/Development/Battleship.exe (profiler counters)
/// The label is taken from  -buildLabel &lt;name&gt;  (default "current"). A build report (sizes, largest assets)
/// is written next to the build as build_report.txt.
/// </summary>
public static class CourseworkBuild
{
    public static void Release() { Build(false); }
    public static void Development() { Build(true); }

    static string Arg(string name, string def)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : def;
    }

    static void Build(bool dev)
    {
        string label = Arg("-buildLabel", "current");
        string dir = Path.GetFullPath(Path.Combine("Builds", label, dev ? "Development" : "Release"));
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(dir, "Battleship.exe"),
            target = BuildTarget.StandaloneWindows64,
            // Optimisation (coursework, build): LZ4HC-compressed player data (smaller build, fast LZ4 decompression).
            options = (dev ? BuildOptions.Development : BuildOptions.None) | BuildOptions.CompressWithLz4HC
        };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        sw.Stop();

        var sb = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;
        long folderBytes = Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) : 0;
        long dataBytes = Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
            .Where(f => f.Contains("_Data")).Sum(f => new FileInfo(f).Length) : 0;
        sb.AppendLine("result=" + report.summary.result);
        sb.AppendLine("development=" + dev);
        sb.AppendLine("build_time_s=" + sw.Elapsed.TotalSeconds.ToString("F1", inv));
        sb.AppendLine("total_size_mb=" + (folderBytes / 1048576.0).ToString("F2", inv));
        sb.AppendLine("data_folder_mb=" + (dataBytes / 1048576.0).ToString("F2", inv));
        sb.AppendLine("report_total_size_mb=" + (report.summary.totalSize / 1048576.0).ToString("F2", inv));
        sb.AppendLine();
        sb.AppendLine("# size by asset type (packed assets)");
        var assets = report.packedAssets.SelectMany(p => p.contents).ToList();
        foreach (var g in assets.GroupBy(a => a.type.Name).OrderByDescending(g => g.Sum(a => (long)a.packedSize)))
            sb.AppendLine(g.Key + "=" + (g.Sum(a => (long)a.packedSize) / 1048576.0).ToString("F3", inv));
        sb.AppendLine();
        sb.AppendLine("# 30 largest assets");
        foreach (var a in assets.OrderByDescending(a => a.packedSize).Take(30))
            sb.AppendLine((a.packedSize / 1048576.0).ToString("F3", inv) + " MB  " + a.type.Name + "  " + a.sourceAssetPath);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "build_report.txt"), sb.ToString());
        Debug.Log("COURSEWORK BUILD " + report.summary.result + " -> " + dir);
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
