using MilkcapWallpaper.Catalog;

namespace MilkcapWallpaper.Catalog.Models;

public sealed class WallpaperEntry
{
	public string Id { get; set; }

	public string Name { get; set; }

	public WallpaperType Type { get; set; }

	public string CategoryId { get; set; }

	public int CategoryIndex { get; set; }
}
