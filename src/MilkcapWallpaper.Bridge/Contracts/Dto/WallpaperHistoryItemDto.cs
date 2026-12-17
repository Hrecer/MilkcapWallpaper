using MilkcapWallpaper.Core.Abstractions.Enums;

namespace MilkcapWallpaper.Bridge.Dto;

public sealed class WallpaperHistoryItemDto
{
	public string Guid { get; set; }

	public string Name { get; set; }

	public WallpaperKind Kind { get; set; }

	public string PreviewPath { get; set; }

	public bool HasPreview { get; set; }

	public bool IsAvailable { get; set; }
}
