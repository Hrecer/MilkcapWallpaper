using MilkcapWallpaper.Core.Abstractions.Enums;

namespace MilkcapWallpaper.Core.Abstractions.Models;

public sealed class WallpaperApplyRequest
{
	public string Id { get; set; }

	public string Title { get; set; }

	public WallpaperKind Kind { get; set; }

	public string MediaPath { get; set; }

	public WallpaperRuntimeSettings Settings { get; set; } = new WallpaperRuntimeSettings();
}
