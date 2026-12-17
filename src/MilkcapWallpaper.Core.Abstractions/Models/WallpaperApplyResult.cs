namespace MilkcapWallpaper.Core.Abstractions.Models;

public sealed class WallpaperApplyResult
{
	public bool Succeeded { get; set; }

	public string ErrorMessage { get; set; }
}
