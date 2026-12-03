using G.App.VisionMaster.OpenCV.Projects;
using G.Extensions.ApplicationBase;
using G.Modules.Guide;
using G.Services.Setting;
using G.Themes.Colors;
using G.VisionMaster.NodeData;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Media.Imaging;

namespace RRD.Vision;

public partial class App : ApplicationBase
{
    public App()
    {
        // 锚定工作目录到 exe 目录：VS 启动时 CWD=项目根，导致 Assets/Data/log4net.config 等
        // 相对路径全部解析失败（闪屏卡死在"正在加载项目数据"）
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // 单实例检测：框架原逻辑检测到已有实例会静默退出（用户以为"双击没反应"），此处改为明确提示
        string mutexName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
        try
        {
            if (System.Threading.Mutex.TryOpenExisting(mutexName, out var mutex))
            {
                mutex.Dispose();
                MessageBox.Show("RRD-Vision 已在运行，请勿重复启动。\n如界面不可见，请在任务管理器中结束 RRD.Vision 进程后重试。",
                    "RRD-Vision", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
        }
        catch (UnauthorizedAccessException)
        {
            // 无权限打开同名内核对象，视为已有实例
            MessageBox.Show("RRD-Vision 已在运行，请勿重复启动。", "RRD-Vision", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }
        base.OnStartup(e);
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);
        services.AddApplicationServices();
        services.AddProject<VisionProjectService>(x =>
        {
            x.Extenstion = ".json";
            x.JsonSerializerService = new NewtonsoftJsonSerializerService();
        });
    }

    protected override void Configure(IApplicationBuilder app)
    {
        base.Configure(app);

        app.UseSplashScreenOptions(x =>
        {
            x.ProductFontSize = 55;
            x.Product = "RRD-Vision";
            x.Sub = "工业视觉检测系统";
        });
        IocSetting.Instance.Save(out _);
        app.UseApplicationOptions(x =>
        x.UseThemeModuleOptions(x =>
        {
            x.UseColorThemeOptions(x =>
            {
                x.ColorResource = x.ColorResources.OfType<DarkColorResource>().FirstOrDefault();
            });
        }));

        app.UseSettingDataOptions(x =>
        {
            x.Add(VisionSettings.Instance);
        });

        // 关闭启动时自动弹出的新手向导（菜单"帮助→向导"手动入口保留）
        // 注意：不能用 UseDefaultModuleOptions，其内部会覆盖闪屏等模块配置并导致启动卡死
        GuideOptions.Instance.UseOnLoad = false;
    }

    protected override G.Services.AppPath.IAppPathServce CreateAppPathServce()
    {
        // 日志路径：exe 目录下 Data\Log（相对路径，随部署走）
        return new RrdAppPathService();
    }

    protected override System.Windows.Window CreateMainWindow(StartupEventArgs e)
    {
        // 工业做法：直接引用开源框架的主窗口，零拷贝、单一来源
        var window = new G.App.VisionMaster.OpenCV.MainWindow();
        // 覆盖开源框架样式里的 {h:Logo} 图标（本地值优先于样式 Setter）
        // OnLoad 立即解码并释放文件句柄，避免占用 exe 目录下的 rrd.ico；取最大帧，小尺寸由系统缩放
        string iconPath = Path.Combine(AppContext.BaseDirectory, "rrd.ico");
        window.Icon = File.Exists(iconPath)
            ? new IconBitmapDecoder(new Uri(iconPath), BitmapCreateOptions.None, BitmapCacheOption.OnLoad)
                .Frames.OrderByDescending(x => x.PixelWidth).First()
            : null;
        return window;
    }
}
