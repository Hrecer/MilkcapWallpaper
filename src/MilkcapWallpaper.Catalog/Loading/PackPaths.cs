using System.IO;
using MilkcapWallpaper.Catalog.Models;
using MilkcapWallpaper.Catalog;

namespace MilkcapWallpaper.Catalog;

internal static class PackPaths
{
	public static string GetTypeFolder(WallpaperType type)
	{
		return type == WallpaperType.Static ? "still" : "motion";
	}

	public static string GetItemDirectory(WallpaperEntry entry, string packRoot)
	{
		if (entry == null || string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(packRoot))
		{
			return null;
		}
		string relative = Path.Combine("library", GetTypeFolder(entry.Type), entry.Id);
		string full = Path.Combine(packRoot, relative);
		return Directory.Exists(full) ? full : null;
	}
}
