using System.Threading.Tasks;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Bridge.Shell;

namespace MilkcapWallpaper.PageServices;

public sealed class ConfigStore : IConfigStore
{
	private readonly IConfigService config;

	public ConfigStore(IConfigService config)
	{
		this.config = config;
	}

	public Task<bool> GetAutoSetWallpaperOnStartAsync()
	{
		return Task.FromResult(config.AutoSetWallpaperOnStart);
	}

	public Task SetAutoSetWallpaperOnStartAsync(bool value)
	{
		config.AutoSetWallpaperOnStart = value;
		return Task.CompletedTask;
	}
}
