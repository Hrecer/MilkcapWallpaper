using System.Threading.Tasks;
using MilkcapWallpaper.Bridge.Dto;
using MilkcapWallpaper.Core.Abstractions.Enums;

namespace MilkcapWallpaper.Bridge.Services;

public interface IWallpaperPageService
{
	Task<WallpaperPageStateDto> GetStateAsync();

	Task SwitchTypeAsync(WallpaperKind kind);

	Task SelectCategoryAsync(int index);

	Task SearchAsync(string keyword);

	Task ExitSearchAsync();

	Task LoadNextPageAsync();

	Task<bool> SetWallpaperAsync(string guid, bool clickUse);

	Task StopWallpaperAsync();

	Task<WallpaperPreviewMediaDto> GetPreviewMediaAsync(string guid);

	Task<WallpaperHistoryStateDto> GetHistoryStateAsync();

	Task ClearHistoryAsync();
}
