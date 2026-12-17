using MilkcapWallpaper.Core.Abstractions.Enums;

namespace MilkcapWallpaper.Bridge.Dto;

// 预览浮层按需请求：列表 DTO 不携带媒体 URL，避免每次刷新都扫描壁纸目录。
public sealed class WallpaperPreviewMediaDto
{
	public string Guid { get; set; }

	public string Name { get; set; }

	public WallpaperKind Kind { get; set; }

	public string PreviewUrl { get; set; }

	public string MediaUrl { get; set; }

	public bool HasPreview { get; set; }

	public bool HasMedia { get; set; }
}
