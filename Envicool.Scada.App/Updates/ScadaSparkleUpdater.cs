using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using NetSparkleUpdater;
using NetSparkleUpdater.Interfaces;
using NetSparkleUpdater.SignatureVerifiers;

namespace Envicool.Scada.App.Updates;

/// <summary>
/// 扩展 NetSparkle：Windows 下支持 .zip 包解压覆盖安装（配合 appcast.xml）。
/// </summary>
public sealed class ScadaSparkleUpdater : SparkleUpdater
{
    private readonly string[] _preserveDirectories;
    private readonly string[] _preserveFiles;

    public ScadaSparkleUpdater(
        string appcastUrl,
        ISignatureVerifier signatureVerifier,
        IEnumerable<string>? preserveDirectories = null,
        IEnumerable<string>? preserveFiles = null)
        : base(appcastUrl, signatureVerifier)
    {
        _preserveDirectories = preserveDirectories?.ToArray() ?? ["config", "data", "logs"];
        _preserveFiles = preserveFiles?.ToArray() ?? ["appsettings.json"];
    }

    protected override async Task RunDownloadedInstaller(string downloadFilePath)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) &&
            string.Equals(Path.GetExtension(downloadFilePath), ".zip", StringComparison.OrdinalIgnoreCase))
        {
            await RunWindowsZipInstallerAsync(downloadFilePath);
            return;
        }

        await base.RunDownloadedInstaller(downloadFilePath);
    }

    private async Task RunWindowsZipInstallerAsync(string zipPath)
    {
        LogWriter?.PrintMessage("Running Windows ZIP update: {0}", zipPath);

        var executableName = RestartExecutableName;
        var targetDir = RestartExecutablePath;
        var stagingDir = Path.Combine(Path.GetTempPath(), "EnvicoolScada-update-" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(stagingDir);
            ZipFile.ExtractToDirectory(zipPath, stagingDir, overwriteFiles: true);
            var sourceDir = ResolvePublishRoot(stagingDir, executableName);

            var batchPath = Path.Combine(Path.GetTempPath(), "EnvicoolScada-apply-update-" + Guid.NewGuid().ToString("N") + ".cmd");
            await File.WriteAllTextAsync(batchPath, BuildZipApplyBatchScript(
                sourceDir,
                targetDir,
                executableName,
                ProcessIDToKillBeforeInstallerRuns,
                RelaunchAfterUpdate), new UTF8Encoding(false));

            LogWriter?.PrintMessage("ZIP apply batch: {0}", batchPath);

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = batchPath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                }
            };

            process.Start();
        }
        catch (Exception ex)
        {
            LogWriter?.PrintMessage("ZIP update failed: {0}", ex.Message);
            UIFactory?.ShowUnknownInstallerFormatMessage(zipPath);
        }
    }

    private string BuildZipApplyBatchScript(
        string sourceDir,
        string targetDir,
        string executableName,
        string processId,
        bool relaunch)
    {
        var robocopyExcludeDirs = string.Join(" ", _preserveDirectories.Select(d => $@"/XD ""{d}"""));
        var robocopyExcludeFiles = string.Join(" ", _preserveFiles.Select(f => $@"/XF ""{f}"""));
        var relaunchLine = relaunch
            ? $"cd /d \"{targetDir}\"{Environment.NewLine}start \"\" \"{executableName}\"{Environment.NewLine}"
            : string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("chcp 65001 > nul");
        sb.AppendLine("setlocal");
        sb.AppendLine("set /A counter=0");
        sb.AppendLine(":waitloop");
        sb.AppendLine("set /A counter+=1");
        sb.AppendLine("if %counter% GEQ 90 exit /b 1");
        sb.AppendLine($"tasklist | findstr /R \"\\<{processId}\\>\" > nul");
        sb.AppendLine("if not errorlevel 1 (");
        sb.AppendLine("    timeout /t 1 > nul");
        sb.AppendLine("    goto waitloop");
        sb.AppendLine(")");
        sb.AppendLine($"robocopy \"{sourceDir}\" \"{targetDir}\" /E {robocopyExcludeDirs} {robocopyExcludeFiles} /R:2 /W:2 /NFL /NDL /NJH /NJS /nc /ns /np");
        sb.AppendLine("if %ERRORLEVEL% GEQ 8 exit /b %ERRORLEVEL%");
        if (!string.IsNullOrEmpty(relaunchLine))
            sb.Append(relaunchLine);
        sb.AppendLine("endlocal");
        return sb.ToString();
    }

    private static string ResolvePublishRoot(string stagingDir, string executableName)
    {
        var direct = Path.Combine(stagingDir, executableName);
        if (File.Exists(direct))
            return stagingDir;

        var matches = Directory.GetFiles(stagingDir, executableName, SearchOption.AllDirectories);
        if (matches.Length > 0)
            return Path.GetDirectoryName(matches[0])!;

        var subDirs = Directory.GetDirectories(stagingDir);
        if (subDirs.Length == 1)
        {
            var nested = Path.Combine(subDirs[0], executableName);
            if (File.Exists(nested))
                return subDirs[0];
        }

        return stagingDir;
    }
}
