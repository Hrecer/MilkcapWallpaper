using System.Threading.Tasks;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Bridge.Shell;
using MilkcapWallpaper.Core.Abstractions;
using MilkcapWallpaper.Core.Abstractions.Models;
using MilkcapWallpaper.Runtime;

namespace MilkcapWallpaper.PageServices;

public sealed class PageShell : IPageShell
{
	private static IWallpaperApplication Wallpaper => WallpaperRuntime.Current;

	private readonly IConfigService config;

	public PageShell(IConfigService config)
	{
		this.config = config;
	}

	public Task<string> GetActiveWallpaperGuidAsync()
	{
		return Task.FromResult(Wallpaper.IsShowing ? Wallpaper.GetStatus().ActiveId : null);
	}

	public Task StopWallpaperAsync()
	{
		Program.CurrentApp.StopWallpaperFromHost();
		return Task.CompletedTask;
	}

	public Task ApplyDynamicWallpaperSettingsAsync()
	{
		Wallpaper.UpdateRuntimeSettings(WallpaperConfigurationMapper.ToSettings(config));
		return Task.CompletedTask;
	}

	public Task SaveConfigAsync()
	{
		Program.CurrentApp.SaveConfig();
		return Task.CompletedTask;
	}
}
