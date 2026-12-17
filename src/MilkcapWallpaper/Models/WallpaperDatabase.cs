namespace MilkcapWallpaper.Models;

public sealed class WallpaperDatabase
{
	public WallpaperInfo[] WallpaperInfos { get; set; }

	public string[] StaticCategories { get; set; }

	public string[] DynamicCategories { get; set; }
}
