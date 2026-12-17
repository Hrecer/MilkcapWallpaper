using System.Threading.Tasks;

namespace MilkcapWallpaper.Bridge.Shell;

// 页面侧访问宿主能力的统一接口；实现与 App.xaml.cs 暴露的能力一一对应。
public interface IPageShell
{
	Task<string> GetActiveWallpaperGuidAsync();

	Task StopWallpaperAsync();

	Task ApplyDynamicWallpaperSettingsAsync();

	Task SaveConfigAsync();
}
