using G.Extensions.AppPath;

namespace RRD.Vision;

/// <summary>
/// RRD 路径服务：所有运行数据（设置/项目/日志/缓存/模板）统一放在 exe 目录下 Data 文件夹，
/// 绿色部署——整个程序目录拷走即可，不写系统目录、不依赖当前用户
/// </summary>
public class RrdAppPathService : AppPathServce
{
    private static string Root => System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");

    private static string Sub(string name) => System.IO.Path.Combine(Root, name);

    public override string AppPath => Root;

    public override string Default => Root;

    public override string Config => Sub("Config");

    public override string Data => Root;

    public override string Setting => Sub("Setting");

    public override string License => Sub("License");

    public override string Log => Sub("Log");

    public override string Project => Sub("Project");

    public override string Template => Sub("Template");

    public override string Cache => Sub("Cache");

    /// <summary>无登录系统，用户目录直接用 Default（子目录自动跟随）</summary>
    public override string UserPath => Default;

    /// <summary>用户数据目录：基类会拼成 Default\Data（即 Data\Data），改为落到 Template，存放 diagramtemplates.json</summary>
    public override string UserData => Sub("Template");
}
