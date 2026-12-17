namespace MilkcapWallpaper.Catalog.Models;

public sealed class WallpaperCatalog
{
	public WallpaperEntry[] Entries { get; set; }

	public string[] StaticCategories { get; set; }

	public string[] DynamicCategories { get; set; }
}
