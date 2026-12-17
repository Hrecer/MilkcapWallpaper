using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Catalog.Models;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Models;

namespace MilkcapWallpaper.Runtime;

public static class WallpaperHelper
{
	private static WallpaperDatabase dataBase;

	private static readonly object dataBaseLock = new object();

	public static string PackRoot => CatalogLoader.PackRoot;

	public static void ResetCache()
	{
		lock (dataBaseLock)
		{
			dataBase = null;
		}
	}

	public static string GetPreviewPath(WallpaperInfo info)
	{
		if (info == null)
		{
			return null;
		}
		WallpaperEntry entry = ToEntry(info);
		return entry != null ? MediaResolver.GetPreviewPath(entry, CatalogLoader.PackRoot) : null;
	}

	public static string GetBestPackPath(WallpaperInfo info)
	{
		if (info == null)
		{
			return null;
		}
		WallpaperEntry entry = ToEntry(info);
		return entry != null ? MediaResolver.GetBestPath(entry, CatalogLoader.PackRoot) : null;
	}

	public static Task<string> GetWallpaperFileAsync(WallpaperInfo info, bool isPreview)
	{
		if (info == null)
		{
			throw new ArgumentNullException("info");
		}
		return Task.FromResult(isPreview ? GetPreviewPath(info) : GetBestPackPath(info));
	}

	public static async Task<WallpaperDatabase> GetDataBaseAsync()
	{
		lock (dataBaseLock)
		{
			if (dataBase != null)
			{
				return dataBase;
			}
		}
		WallpaperCatalog catalog = await CatalogLoader.LoadAsync();
		if (catalog == null)
		{
			AppLogger.Logger.Debug("Offline wallpaper pack not found or invalid (MilkcapWallpaper/taxonomy.json).", "Wallpaper");
			return null;
		}
		WallpaperInfo[] infos = catalog.Entries
			.Select(e => new WallpaperInfo
			{
				GUID = e.Id,
				Name = e.Name,
				Type = e.Type,
				Category = e.CategoryIndex,
				CategoryId = e.CategoryId,
			})
			.ToArray();
		lock (dataBaseLock)
		{
			if (dataBase == null)
			{
				dataBase = new WallpaperDatabase
				{
					WallpaperInfos = infos,
					StaticCategories = catalog.StaticCategories,
					DynamicCategories = catalog.DynamicCategories,
				};
			}
		}
		AppLogger.Logger.Debug($"Offline wallpaper catalog loaded: {dataBase.WallpaperInfos?.Length ?? 0} wallpapers", "Wallpaper");
		return dataBase;
	}

	public static async Task<WallpaperInfo> FindWallpaperAsync(string guid)
	{
		if (string.IsNullOrWhiteSpace(guid))
		{
			return null;
		}
		WallpaperDatabase database = await GetDataBaseAsync();
		return FindWallpaper(database, guid);
	}

	public static WallpaperInfo FindWallpaper(WallpaperDatabase database, string guid)
	{
		if (database?.WallpaperInfos == null || string.IsNullOrWhiteSpace(guid))
		{
			return null;
		}
		string target = guid.Trim();
		return database.WallpaperInfos.FirstOrDefault((WallpaperInfo info) => info != null && string.Equals(info.GUID, target, StringComparison.OrdinalIgnoreCase));
	}

	private static WallpaperEntry ToEntry(WallpaperInfo info)
	{
		if (info == null || string.IsNullOrWhiteSpace(info.GUID))
		{
			return null;
		}
		return new WallpaperEntry
		{
			Id = info.GUID,
			Name = info.Name,
			Type = info.Type,
			CategoryId = info.CategoryId,
			CategoryIndex = info.Category,
		};
	}
}
