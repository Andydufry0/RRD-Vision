using System.IO;
using System.Windows.Media;

namespace G.Extensions.FontIcon;

public static class IconFontFamilys
{
    public static FontFamily SystemSegoeMDL2Asset => new FontFamily("Segoe MDL2 Assets");

    public static FontFamily SystemSegoeFluentIcons => new FontFamily("Segoe Fluent Icons");

    //public static FontFamily SegoeMDL2Asset => new FontFamily(new Uri("pack://application:,,,/G.Extensions.FontIcon;component/Assets/SegMDL2.ttf"), "Segoe MDL2 Assets");
    public static FontFamily LocationSegoeMDL2Asset
    {
        get
        {
            // Windows 字体许可禁止再分发 ttf，文件缺失时回退系统字体
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets/SegMDL2.ttf");
            return File.Exists(path) ? Fonts.GetFontFamilies(path).FirstOrDefault() : SystemSegoeMDL2Asset;
        }
    }

    public static FontFamily LocationSegoeFluentIcons
    {
        get
        {
            // Windows 字体许可禁止再分发 ttf，文件缺失时回退系统字体
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets/Segoe Fluent Icons.ttf");
            return File.Exists(path) ? Fonts.GetFontFamilies(path).FirstOrDefault() : SystemSegoeFluentIcons;
        }
    }
}

