using System.Collections.Generic;
using MilkcapWallpaper.Core.Abstractions.Enums;

namespace MilkcapWallpaper.Bridge.Dto;

public sealed class WallpaperPageStateDto
{
	public WallpaperKind Kind { get; set; }

	public bool IsLoading { get; set; }

	public bool IsSearchView { get; set; }

	public bool IsSearchEmpty { get; set; }

	public string SearchKeyword { get; set; }

	public IReadOnlyList<string> Categories { get; set; }

	public int SelectedCategoryIndex { get; set; }

	public string ActiveWallpaperGuid { get; set; }

	public IReadOnlyList<WallpaperDto> Items { get; set; }

	public IReadOnlyList<WallpaperDto> StorageItems { get; set; }
}
