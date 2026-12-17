using System;
using System.IO;
using System.Linq;
using MilkcapWallpaper.History;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Models;
using MilkcapWallpaper.Bridge.Dto;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Runtime;

namespace MilkcapWallpaper.PageServices;

internal static class PageDtoMapper
{
	internal static WallpaperDto Map(WallpaperInfo info)
	{
		if (info == null)
		{
			return null;
		}
		string previewPath = WallpaperHelper.GetPreviewPath(info);
		return new WallpaperDto
		{
			Guid = info.GUID,
			Name = info.Name,
			PreviewPath = ToAssetUrl(previewPath),
			HasPreview = !string.IsNullOrEmpty(previewPath) && File.Exists(previewPath),
		};
	}

	internal static WallpaperHistoryItemDto MapHistory(WallpaperHistoryEntry entry, WallpaperInfo info)
	{
		if (entry == null)
		{
			return null;
		}
		WallpaperInfo reference = info ?? new WallpaperInfo
		{
			GUID = entry.Guid,
			Name = entry.Name,
			Type = entry.Type,
		};
		string previewPath = WallpaperHelper.GetPreviewPath(reference);
		string mediaPath = WallpaperHelper.GetBestPackPath(reference);
		bool isAvailable = info != null && !string.IsNullOrEmpty(mediaPath) && File.Exists(mediaPath);
		string name = string.IsNullOrWhiteSpace(info?.Name) ? (string.IsNullOrWhiteSpace(entry.Name) ? entry.Guid : entry.Name) : info.Name;
		return new WallpaperHistoryItemDto
		{
			Guid = entry.Guid,
			Name = name,
			Kind = ToKind(info?.Type ?? entry.Type),
			PreviewPath = ToAssetUrl(previewPath),
			HasPreview = !string.IsNullOrEmpty(previewPath) && File.Exists(previewPath),
			IsAvailable = isAvailable,
		};
	}

	internal static WallpaperKind ToKind(WallpaperType type) => (type == WallpaperType.Dynamic) ? WallpaperKind.Dynamic : WallpaperKind.Static;

	internal static WallpaperType ToType(WallpaperKind kind) => (kind == WallpaperKind.Dynamic) ? WallpaperType.Dynamic : WallpaperType.Static;

	internal static string ToAssetUrl(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return path;
		}
		if (!Path.IsPathRooted(path) && !File.Exists(path))
		{
			return path;
		}
		string full;
		try
		{
			full = Path.GetFullPath(path);
		}
		catch (ArgumentException)
		{
			return path;
		}
		catch (NotSupportedException)
		{
			return path;
		}
		string packRootRaw = WallpaperHelper.PackRoot;
		if (!string.IsNullOrWhiteSpace(packRootRaw))
		{
			string packRoot = Path.GetFullPath(packRootRaw);
			if (IsUnder(full, packRoot))
			{
				return ToUrl(WebHostNames.AssetHost, full.Substring(packRoot.Length));
			}
		}
		return path;
	}

	private static bool IsUnder(string fullPath, string root)
	{
		return fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
	}

	private static string ToUrl(string host, string relativePath)
	{
		string[] segments = relativePath.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
			.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
		return "https://" + host + "/" + string.Join("/", segments.Select(Uri.EscapeDataString));
	}
}
