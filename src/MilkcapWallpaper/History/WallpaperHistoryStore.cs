using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Models;
using Newtonsoft.Json;

namespace MilkcapWallpaper.History;

public sealed class WallpaperHistoryEntry
{
	public string Guid { get; set; }

	public WallpaperType Type { get; set; }

	public string Name { get; set; }
}

public sealed class WallpaperHistoryStore
{
	public const int MaxEntries = 12;

	private readonly AtomicConfigWriter writer;

	private readonly List<WallpaperHistoryEntry> entries = new List<WallpaperHistoryEntry>();

	public WallpaperHistoryStore(string filePath)
	{
		writer = new AtomicConfigWriter(filePath, Encoding.UTF8);
	}

	public WallpaperHistoryEntry LastUsed => entries.Count > 0 ? entries[0] : null;

	public bool HasEntries => entries.Count > 0;

	public IReadOnlyList<WallpaperHistoryEntry> Entries => entries.ToList();

	public void Load()
	{
		HistoryFile file = writer.Load(Deserialize, out _);
		entries.Clear();
		if (file?.Items != null)
		{
			foreach (WallpaperHistoryEntry item in file.Items)
			{
				if (item == null || string.IsNullOrWhiteSpace(item.Guid))
				{
					continue;
				}
				string normalizedGuid = item.Guid.Trim().ToLowerInvariant();
				if (entries.Any((WallpaperHistoryEntry existing) => string.Equals(existing.Guid, normalizedGuid, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				entries.Add(new WallpaperHistoryEntry
				{
					Guid = normalizedGuid,
					Type = item.Type,
					Name = string.IsNullOrWhiteSpace(item.Name) ? normalizedGuid : item.Name,
				});
				if (entries.Count >= MaxEntries)
				{
					break;
				}
			}
		}
	}

	public bool Record(WallpaperInfo info)
	{
		if (info == null || string.IsNullOrWhiteSpace(info.GUID))
		{
			return false;
		}
		string guid = info.GUID.Trim().ToLowerInvariant();
		entries.RemoveAll((WallpaperHistoryEntry entry) => string.Equals(entry.Guid, guid, StringComparison.OrdinalIgnoreCase));
		entries.Insert(0, new WallpaperHistoryEntry
		{
			Guid = guid,
			Type = info.Type,
			Name = string.IsNullOrWhiteSpace(info.Name) ? guid : info.Name,
		});
		if (entries.Count > MaxEntries)
		{
			entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
		}
		Persist();
		return true;
	}

	public void Clear()
	{
		if (entries.Count == 0)
		{
			return;
		}
		entries.Clear();
		Persist();
	}

	public void FlushPendingWrites()
	{
		writer.FlushPendingWrites();
	}

	private void Persist()
	{
		if (!writer.CanSave)
		{
			return;
		}
		try
		{
			string content = JsonConvert.SerializeObject(new HistoryFile
			{
				Version = 1,
				Items = entries,
			}, new JsonSerializerSettings
			{
				NullValueHandling = NullValueHandling.Ignore,
			});
			writer.SaveAsync(content);
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Save wallpaper history failed: " + ex, "History");
		}
	}

	private static HistoryFile Deserialize(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			throw new JsonSerializationException("The wallpaper history is empty.");
		}
		return JsonConvert.DeserializeObject<HistoryFile>(json) ?? throw new JsonSerializationException("The wallpaper history is null.");
	}

	private sealed class HistoryFile
	{
		public int Version { get; set; } = 1;

		public List<WallpaperHistoryEntry> Items { get; set; }
	}
}
