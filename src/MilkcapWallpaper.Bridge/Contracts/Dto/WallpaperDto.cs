using System.Collections.Generic;

namespace MilkcapWallpaper.Bridge.Dto;

public sealed class WallpaperDto
{
	public string Guid { get; set; }

	public string Name { get; set; }

	public string PreviewPath { get; set; }

	// 指示预览图是否已写入磁盘；未就绪时前端显示占位卡片。
	public bool HasPreview { get; set; }
}
