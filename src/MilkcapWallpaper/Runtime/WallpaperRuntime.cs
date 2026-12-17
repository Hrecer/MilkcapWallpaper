using MilkcapWallpaper.Core.Abstractions;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Core.Abstractions.Models;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Models;
using MilkcapWallpaper.Config;

namespace MilkcapWallpaper.Runtime;

public static class WallpaperRuntime
{
	public static IWallpaperApplication Current { get; internal set; }
}

public static class WallpaperConfigurationMapper
{
	public static WallpaperApplyRequest ToRequest(WallpaperInfo info, IConfigService config)
	{
		if (info == null)
		{
			return null;
		}
		return new WallpaperApplyRequest
		{
			Id = info.GUID,
			Title = info.Name,
			Kind = info.Type == WallpaperType.Static ? WallpaperKind.Static : WallpaperKind.Dynamic,
			MediaPath = info.LocalPath,
			Settings = ToSettings(config),
		};
	}

	public static WallpaperRuntimeSettings ToSettings(IConfigService config)
	{
		if (config == null)
		{
			return new WallpaperRuntimeSettings();
		}
		return new WallpaperRuntimeSettings
		{
			Loop = true,
			Mute = true,
			KeepScreenOn = config.EnableDynamicWallpaperAutoSleep,
			AutoPauseWhenFullScreen = config.AutoPauseWhenFullScreen,
			AutoPauseWhenMaximized = config.AutoPauseWhenMaximized,
			ManualPause = config.ManualPauseDynamicWallpaper,
		};
	}
}
