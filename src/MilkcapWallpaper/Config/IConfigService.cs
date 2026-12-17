using System.Threading.Tasks;

namespace MilkcapWallpaper.Config;

public interface IConfigService
{
	bool StartWithoutOpenMain { get; set; }

	bool AutoSetWallpaperOnStart { get; set; }

	bool AutoPauseWhenFullScreen { get; set; }

	bool AutoPauseWhenMaximized { get; set; }

	bool EnableDynamicWallpaperAutoSleep { get; set; }

	bool ManualPauseDynamicWallpaper { get; set; }

	bool IsStartup { get; set; }

	string ProductName { get; }

	string WallpaperPackPath { get; set; }

	Task SaveAsync();
}
