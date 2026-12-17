using System.Collections.Generic;

namespace MilkcapWallpaper.Bridge.Dto;

public sealed class WallpaperHistoryStateDto
{
	public string ActiveWallpaperGuid { get; set; }

	public IReadOnlyList<WallpaperHistoryItemDto> Items { get; set; }
}
