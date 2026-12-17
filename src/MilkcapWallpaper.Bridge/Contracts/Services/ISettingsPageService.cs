using System.Threading.Tasks;
using MilkcapWallpaper.Bridge.Dto;

namespace MilkcapWallpaper.Bridge.Services;

public interface ISettingsPageService
{
	Task<bool> CheckAutoStartAsync();

	Task SetAutoStartAsync(bool enable);

	Task<WallpaperCacheStateDto> GetWallpaperCacheStateAsync();

	Task ClearWallpaperCacheAsync();

	Task<WallpaperPackStateDto> GetWallpaperPackStateAsync();

	Task<WallpaperPackStateDto> ChooseWallpaperPackPathAsync();

	Task<DynamicWallpaperSettingsDto> GetDynamicWallpaperSettingsAsync();

	Task SetDynamicWallpaperSettingsAsync(DynamicWallpaperSettingsDto settings);

	Task<GeneralSettingsDto> GetGeneralStateAsync();

	Task SetGeneralFieldAsync(string field, object value);
}
