namespace MilkcapWallpaper.Core.Abstractions.Models;

public sealed class WallpaperRuntimeSettings
{
	public bool Loop { get; set; } = true;

	public bool Mute { get; set; } = true;

	public bool KeepScreenOn { get; set; }

	public bool AutoPauseWhenFullScreen { get; set; } = true;

	public bool AutoPauseWhenMaximized { get; set; } = true;

	public bool ManualPause { get; set; }
}
