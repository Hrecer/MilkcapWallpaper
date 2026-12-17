using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MilkcapWallpaper.Catalog.Models;
using MilkcapWallpaper.Catalog;
using Newtonsoft.Json;

namespace MilkcapWallpaper.Catalog;

public static class CatalogLoader
{
	private static WallpaperCatalog catalog;

	private static readonly SemaphoreSlim loadSemaphore = new SemaphoreSlim(1, 1);

	private static string customPackRoot;

	public static string PackRoot => customPackRoot;

	public static void SetCustomPackRoot(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			customPackRoot = null;
			return;
		}
		try
		{
			customPackRoot = Path.GetFullPath(path.Trim());
		}
		catch (Exception)
		{
			customPackRoot = null;
		}
	}

	public static void Reset()
	{
		loadSemaphore.Wait();
		try
		{
			catalog = null;
		}
		finally
		{
			loadSemaphore.Release();
		}
	}

	public static Task<WallpaperCatalog> LoadAsync()
	{
		if (catalog != null)
		{
			return Task.FromResult(catalog);
		}
		return LoadCoreAsync();
	}

	private static async Task<WallpaperCatalog> LoadCoreAsync()
	{
		await loadSemaphore.WaitAsync().ConfigureAwait(false);
		try
		{
			if (catalog != null)
			{
				return catalog;
			}
			catalog = await Task.Run(BuildCatalog).ConfigureAwait(false);
			return catalog;
		}
		finally
		{
			loadSemaphore.Release();
		}
	}

	private static WallpaperCatalog BuildCatalog()
	{
		string packRoot = PackRoot;
		if (string.IsNullOrWhiteSpace(packRoot))
		{
			return null;
		}
		string taxonomyPath = Path.Combine(packRoot, "taxonomy.json");
		if (!File.Exists(taxonomyPath))
		{
			return null;
		}

		TaxonomyFile taxonomy = JsonConvert.DeserializeObject<TaxonomyFile>(File.ReadAllText(taxonomyPath, Encoding.UTF8));
		if (taxonomy?.Categories == null || taxonomy.Categories.Length == 0)
		{
			return null;
		}

		Dictionary<string, string> categoryNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (TaxonomyCategory category in taxonomy.Categories)
		{
			if (!string.IsNullOrWhiteSpace(category.Id) && !categoryNames.ContainsKey(category.Id))
			{
				categoryNames.Add(category.Id, category.Name ?? category.Id);
			}
		}

		List<WallpaperEntry> entries = new List<WallpaperEntry>();
		Dictionary<WallpaperType, HashSet<string>> presentCategories = new Dictionary<WallpaperType, HashSet<string>>
		{
			{ WallpaperType.Static, new HashSet<string>(StringComparer.OrdinalIgnoreCase) },
			{ WallpaperType.Dynamic, new HashSet<string>(StringComparer.OrdinalIgnoreCase) },
		};
		HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		ScanLibrary(packRoot, WallpaperType.Static, categoryNames, entries, presentCategories[WallpaperType.Static], ids);
		ScanLibrary(packRoot, WallpaperType.Dynamic, categoryNames, entries, presentCategories[WallpaperType.Dynamic], ids);

		Dictionary<WallpaperType, List<string>> categoryIdsByType = new Dictionary<WallpaperType, List<string>>();
		foreach (WallpaperType type in new[] { WallpaperType.Static, WallpaperType.Dynamic })
		{
			categoryIdsByType[type] = taxonomy.Categories
				.Where(c => c != null && presentCategories[type].Contains(c.Id))
				.Select(c => c.Id)
				.ToList();
		}

		foreach (WallpaperEntry entry in entries)
		{
			List<string> idsForType = categoryIdsByType[entry.Type];
			int index = -1;
			for (int i = 0; i < idsForType.Count; i++)
			{
				if (string.Equals(idsForType[i], entry.CategoryId, StringComparison.OrdinalIgnoreCase))
				{
					index = i;
					break;
				}
			}
			entry.CategoryIndex = index >= 0 ? index : 0;
		}

		return new WallpaperCatalog
		{
			Entries = entries.OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToArray(),
			StaticCategories = categoryIdsByType[WallpaperType.Static]
				.Select(id => categoryNames[id])
				.ToArray(),
			DynamicCategories = categoryIdsByType[WallpaperType.Dynamic]
				.Select(id => categoryNames[id])
				.ToArray(),
		};
	}

	private static void ScanLibrary(
		string packRoot,
		WallpaperType type,
		Dictionary<string, string> categoryNames,
		List<WallpaperEntry> entries,
		HashSet<string> presentCategories,
		HashSet<string> ids)
	{
		string library = Path.Combine(packRoot, "library", PackPaths.GetTypeFolder(type));
		if (!Directory.Exists(library))
		{
			return;
		}
		foreach (string directory in Directory.EnumerateDirectories(library).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
		{
			string metaPath = Path.Combine(directory, "meta.json");
			if (!File.Exists(metaPath))
			{
				continue;
			}
			WallpaperMeta meta;
			try
			{
				meta = JsonConvert.DeserializeObject<WallpaperMeta>(File.ReadAllText(metaPath, Encoding.UTF8));
			}
			catch
			{
				continue;
			}
			if (meta == null || meta.Schema != 1 || string.IsNullOrWhiteSpace(meta.Id) || !Guid.TryParse(meta.Id, out _))
			{
				continue;
			}
			if (!string.Equals(meta.Kind, PackPaths.GetTypeFolder(type), StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (!categoryNames.ContainsKey(meta.Category))
			{
				continue;
			}
			if (!ids.Add(meta.Id))
			{
				continue;
			}
			string name = string.IsNullOrWhiteSpace(meta.Title) ? meta.Id.Substring(0, 8) : meta.Title.Trim();
			entries.Add(new WallpaperEntry
			{
				Id = meta.Id.ToLowerInvariant(),
				Name = name,
				Type = type,
				CategoryId = meta.Category,
			});
			presentCategories.Add(meta.Category);
		}
	}

	private sealed class TaxonomyFile
	{
		[JsonProperty("schema")]
		public int Schema { get; set; }

		[JsonProperty("categories")]
		public TaxonomyCategory[] Categories { get; set; }
	}

	private sealed class TaxonomyCategory
	{
		[JsonProperty("id")]
		public string Id { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }
	}

	private sealed class WallpaperMeta
	{
		[JsonProperty("schema")]
		public int Schema { get; set; }

		[JsonProperty("id")]
		public string Id { get; set; }

		[JsonProperty("kind")]
		public string Kind { get; set; }

		[JsonProperty("title")]
		public string Title { get; set; }

		[JsonProperty("category")]
		public string Category { get; set; }
	}
}
