namespace Envicool.Scada.Infrastructure.Options;

public sealed class ScadaProjectOptions
{
    public const string SectionName = "ScadaProject";

    /// <summary>
    /// 工程文件路径。相对路径基于应用程序目录（如 config/scada.project.json）。
    /// </summary>
    public string Path { get; set; } = "config/scada.project.json";
}
