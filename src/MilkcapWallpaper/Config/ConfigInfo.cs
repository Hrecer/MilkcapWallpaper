using Newtonsoft.Json;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Infrastructure.Mvvm;

namespace MilkcapWallpaper.Config;

public sealed class ConfigInfo : ViewModelBase
{
	private bool autoSetWallpaperOnStart = true;

	private string _productName;

	private bool isStartup;

	public bool StartWithoutOpenMain { get; set; }

	public bool AutoSetWallpaperOnStart
	{
		get => autoSetWallpaperOnStart;
		set => Set(ref autoSetWallpaperOnStart, value);
	}

	public bool AutoPauseWhenFullScreen { get; set; } = true;

	public bool AutoPauseWhenMaximized { get; set; } = true;

	public bool EnableDynamicWallpaperAutoSleep { get; set; } = false;

	[JsonIgnore]
	public bool ManualPauseDynamicWallpaper { get; set; }

	public string WallpaperPackPath { get; set; }

	public string ProductName
	{
		get => _productName;
		set
		{
			_productName = value;
			Set(ref _productName, value);
		}
	}

	public bool IsStartup
	{
		get => isStartup;
		set
		{
			isStartup = value;
			Set(ref isStartup, value);
		}
	}

	internal static ConfigInfo DeserializeConfiguration(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			throw new JsonSerializationException("The configuration is empty.");
		}
		return JsonConvert.DeserializeObject<ConfigInfo>(json) ?? throw new JsonSerializationException("The configuration is null.");
	}
}
