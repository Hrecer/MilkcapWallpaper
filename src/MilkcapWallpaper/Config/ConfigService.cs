using System.Threading.Tasks;

namespace MilkcapWallpaper.Config;

public sealed class ConfigService : IConfigService
{
	public bool StartWithoutOpenMain
	{
		get => App.Config.StartWithoutOpenMain;
		set => App.Config.StartWithoutOpenMain = value;
	}

	public bool AutoSetWallpaperOnStart
	{
		get => App.Config.AutoSetWallpaperOnStart;
		set => App.Config.AutoSetWallpaperOnStart = value;
	}

	public bool AutoPauseWhenFullScreen
	{
		get => App.Config.AutoPauseWhenFullScreen;
		set => App.Config.AutoPauseWhenFullScreen = value;
	}

	public bool AutoPauseWhenMaximized
	{
		get => App.Config.AutoPauseWhenMaximized;
		set => App.Config.AutoPauseWhenMaximized = value;
	}

	public bool EnableDynamicWallpaperAutoSleep
	{
		get => App.Config.EnableDynamicWallpaperAutoSleep;
		set => App.Config.EnableDynamicWallpaperAutoSleep = value;
	}

	public bool ManualPauseDynamicWallpaper
	{
		get => App.Config.ManualPauseDynamicWallpaper;
		set => App.Config.ManualPauseDynamicWallpaper = value;
	}

	public bool IsStartup
	{
		get => App.Config.IsStartup;
		set => App.Config.IsStartup = value;
	}

	public string ProductName => App.Config.ProductName;

	public string WallpaperPackPath
	{
		get => App.Config.WallpaperPackPath;
		set => App.Config.WallpaperPackPath = value;
	}

	public Task SaveAsync()
	{
		Program.CurrentApp.SaveConfig();
		return Task.CompletedTask;
	}
}
