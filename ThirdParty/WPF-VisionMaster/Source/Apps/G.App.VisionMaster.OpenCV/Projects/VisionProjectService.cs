namespace G.App.VisionMaster.OpenCV.Projects;

/// <summary>
/// 表示视觉项目服务类。
/// </summary>
public class VisionProjectService : ProjectServiceBase<VisionProjectItem>, ILoginedSplashLoadable
{
    /// <summary>
    /// 初始化 <see cref="VisionProjectService"/> 类的新实例。
    /// </summary>
    /// <param name="options">项目选项。</param>
    public VisionProjectService(IOptions<ProjectOptions> options) : base(options)
    {

    }

    /// <summary>
    /// 创建一个新的视觉项目项。
    /// </summary>
    /// <returns>返回创建的视觉项目项。</returns>
    public override VisionProjectItem Create()
    {
        VisionProjectItem n = new VisionProjectItem();
        n.InitData();
        return n;
    }

    /// <summary>
    /// 加载默认样例项目。
    /// 修复：样例资产目录缺失时原实现会抛异常，导致闪屏加载任务永不完成、启动卡死。
    /// </summary>
    /// <returns>返回默认项目集合，样例资产缺失时返回 null。</returns>
    protected override Projects<VisionProjectItem> LoadDefaultProjects()
    {
        string path = G.Services.AppPath.AppPaths.Instance.DefaultProjects;
        if (!System.IO.Directory.Exists(path))
            return null;
        return base.LoadDefaultProjects();
    }
}
