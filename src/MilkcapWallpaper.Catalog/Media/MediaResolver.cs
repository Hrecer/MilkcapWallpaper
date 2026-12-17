using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MilkcapWallpaper.Catalog.Models;
using MilkcapWallpaper.Catalog;

namespace MilkcapWallpaper.Catalog;

public static class MediaResolver
{
	public static string GetPreviewPath(WallpaperEntry entry, string packRoot)
	{
		if (entry == null || string.IsNullOrWhiteSpace(entry.Id))
		{
			return null;
		}
		string itemDirectory = PackPaths.GetItemDirectory(entry, packRoot);
		if (itemDirectory == null)
		{
			return null;
		}
		string path = Path.Combine(itemDirectory, "poster.jpg");
		return File.Exists(path) ? path : null;
	}

	public static string GetBestPath(WallpaperEntry entry, string packRoot)
	{
		if (entry == null)
		{
			return null;
		}
		string itemDirectory = PackPaths.GetItemDirectory(entry, packRoot);
		if (itemDirectory == null)
		{
			return null;
		}
		string prefix = entry.Type == WallpaperType.Static ? "still-" : "video-";
		string extension = entry.Type == WallpaperType.Static ? ".jpg" : ".mp4";
		List<MediaCandidate> candidates = new List<MediaCandidate>();
		foreach (string path in Directory.EnumerateFiles(itemDirectory))
		{
			MediaCandidate candidate = MediaCandidate.TryParse(Path.GetFileName(path), prefix, extension);
			if (candidate != null)
			{
				candidate.Path = path;
				candidate.Length = new FileInfo(path).Length;
				candidates.Add(candidate);
			}
		}
		MediaCandidate best = candidates
			.OrderByDescending(c => c.Area)
			.ThenByDescending(c => c.IsHq)
			.ThenByDescending(c => c.Length)
			.FirstOrDefault();
		return best?.Path;
	}

	private sealed class MediaCandidate
	{
		public string Path { get; set; }

		public int Width { get; private set; }

		public int Height { get; private set; }

		public bool IsHq { get; private set; }

		public long Length { get; set; }

		public long Area => (long)Width * Height;

		public static MediaCandidate TryParse(string fileName, string prefix, string extension)
		{
			if (string.IsNullOrEmpty(fileName) || !fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			string middle = fileName.Substring(prefix.Length, fileName.Length - prefix.Length - extension.Length);
			bool isHq = middle.EndsWith(".hq", StringComparison.OrdinalIgnoreCase);
			if (isHq)
			{
				middle = middle.Substring(0, middle.Length - 3);
			}
			else
			{
				int marker = middle.LastIndexOf(".hq", StringComparison.OrdinalIgnoreCase);
				if (marker >= 0)
				{
					isHq = true;
					middle = middle.Substring(0, marker);
				}
			}
			string[] parts = middle.Split('x');
			if (parts.Length != 2 || !int.TryParse(parts[0], out int width) || !int.TryParse(parts[1], out int height))
			{
				return null;
			}
			return new MediaCandidate { Width = width, Height = height, IsHq = isHq };
		}
	}
}
