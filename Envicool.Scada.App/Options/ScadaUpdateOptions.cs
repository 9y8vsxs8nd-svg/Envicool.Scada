namespace Envicool.Scada.App.Options;

/// <summary>NetSparkle 自动更新配置（appcast 可放在 HTTP 或共享目录）。</summary>
public sealed class ScadaUpdateOptions
{
    public const string SectionName = "ScadaUpdate";

    public bool Enabled { get; set; } = true;

    /// <summary>appcast.xml 地址，支持 https:// 或 file:// 共享路径。</summary>
    public string AppCastUrl { get; set; } = string.Empty;

    /// <summary>Ed25519 公钥（netsparkle-generate-appcast --generate-keys 生成）。留空则跳过签名校验（仅内网调试）。</summary>
    public string PublicKey { get; set; } = string.Empty;

    public bool CheckOnStartup { get; set; } = true;

    /// <summary>后台轮询间隔（小时），0 表示仅启动时检查一次。</summary>
    public int CheckIntervalHours { get; set; } = 12;

    /// <summary>安装完成后由 NetSparkle 重新启动主程序。</summary>
    public bool RelaunchAfterUpdate { get; set; } = true;

    /// <summary>安装包类型：Zip（推荐，服务端放 zip + appcast.xml）或 Exe（Inno Setup）。</summary>
    public string PackageFormat { get; set; } = "Zip";

    /// <summary>Inno Setup 静默参数（仅 PackageFormat=Exe 时有效）。</summary>
    public string InstallerArguments { get; set; } = "/SILENT /CLOSEAPPLICATIONS /NORESTART";

    /// <summary>zip 覆盖安装时保留的目录（相对程序目录）。</summary>
    public string[] PreserveDirectories { get; set; } = ["config", "data", "logs"];

    /// <summary>zip 覆盖安装时保留的文件（相对程序目录）。</summary>
    public string[] PreserveFiles { get; set; } = ["appsettings.json"];
}
