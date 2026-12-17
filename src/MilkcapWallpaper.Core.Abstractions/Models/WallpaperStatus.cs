using MilkcapWallpaper.Core.Abstractions.Enums;

namespace MilkcapWallpaper.Core.Abstractions.Models;

public sealed class WallpaperStatus
{
	public bool IsPlaying { get; set; }

	public string ActiveId { get; set; }

	public WallpaperKind? ActiveKind { get; set; }
}
