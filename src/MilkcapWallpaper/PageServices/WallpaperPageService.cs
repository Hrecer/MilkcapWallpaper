using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Bridge.Dto;
using MilkcapWallpaper.Bridge.Enums;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Bridge.Services;
using MilkcapWallpaper.Bridge.Shell;
using MilkcapWallpaper.History;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Models;
using MilkcapWallpaper.Runtime;
using MilkcapWallpaper.ViewModels;

namespace MilkcapWallpaper.PageServices;

public sealed class WallpaperPageService : IWallpaperPageService
{
	private readonly IPageShell shell;

	private readonly IConfigService config;

	private readonly WallpaperHistoryStore history;

	public WallpaperPageService(IPageShell shell, IConfigService config, WallpaperHistoryStore history)
	{
		this.shell = shell;
		this.config = config;
		this.history = history;
	}

	private static WallpaperViewModel Vm => WallpaperViewModel.Current;

	public async Task<WallpaperPageStateDto> GetStateAsync()
	{
		WallpaperViewModel vm = Vm;
		if (vm == null)
		{
			return new WallpaperPageStateDto();
		}
		return new WallpaperPageStateDto
		{
			Kind = PageDtoMapper.ToKind(vm.WallpaperType),
			IsLoading = vm.IsLoading,
			IsSearchView = vm.IsSearchView,
			IsSearchEmpty = vm.IsSearchEmpty,
			SearchKeyword = vm.SearchKeyword,
			Categories = vm.Categories?.ToList(),
			SelectedCategoryIndex = vm.SelectedCategoryIndex,
			ActiveWallpaperGuid = await shell.GetActiveWallpaperGuidAsync(),
			Items = MapList(vm.WallPapers),
			StorageItems = MapList(vm.StorageWallPapers),
		};
	}

	public async Task SwitchTypeAsync(WallpaperKind kind)
	{
		WallpaperViewModel vm = Vm;
		if (vm == null)
		{
			return;
		}
		WallpaperType before = vm.WallpaperType;
		await vm.SwitchTypeAsync(PageDtoMapper.ToType(kind));
		// 类型切换后显式刷新分类，使桥接调用与界面绑定保持一致的显示状态。
		if (vm.WallpaperType != before && !vm.IsSearchView && vm.SelectedCategoryIndex >= 0)
		{
			await vm.SwitchCategoryAsync(vm.SelectedCategoryIndex);
		}
	}

	public async Task SelectCategoryAsync(int index)
	{
		WallpaperViewModel vm = Vm;
		if (vm == null)
		{
			return;
		}
		// 显式同步选中索引，使高亮状态、列表内容与当前分类保持一致。
		if (index >= 0)
		{
			vm.SelectedCategoryIndex = index;
		}
		await vm.SwitchCategoryAsync(index);
	}

	public async Task SearchAsync(string keyword)
	{
		WallpaperViewModel vm = Vm;
		if (vm != null)
		{
			await vm.ShowSearchResultsAsync(keyword);
		}
	}

	public async Task ExitSearchAsync()
	{
		WallpaperViewModel vm = Vm;
		if (vm == null)
		{
			return;
		}
		await vm.CancelSearchAsync();
	}

	public Task LoadNextPageAsync()
	{
		WallpaperViewModel vm = Vm;
		if (vm == null || vm.StorageWallPapers == null)
		{
			return Task.CompletedTask;
		}
		return vm.LoadNextPage();
	}

	public async Task<bool> SetWallpaperAsync(string guid, bool clickUse)
	{
		WallpaperInfo info = await WallpaperHelper.FindWallpaperAsync(guid);
		if (info == null)
		{
			return false;
		}
		bool success = await info.SetAsWallpaperAsync(shell: shell, config: config, history: history);
		if (success)
		{
			PageServiceHub.RaiseToast(clickUse ? "壁纸设置成功" : $"预览\"{info.Name}\"壁纸成功", ToastKind.Success);
		}
		return success;
	}

	public async Task StopWallpaperAsync()
	{
		await shell.StopWallpaperAsync();
	}

	public async Task<WallpaperPreviewMediaDto> GetPreviewMediaAsync(string guid)
	{
		WallpaperInfo info = await WallpaperHelper.FindWallpaperAsync(guid);
		if (info == null)
		{
			return null;
		}
		string previewPath = WallpaperHelper.GetPreviewPath(info);
		string mediaPath = WallpaperHelper.GetBestPackPath(info);
		return new WallpaperPreviewMediaDto
		{
			Guid = info.GUID,
			Name = info.Name,
			Kind = PageDtoMapper.ToKind(info.Type),
			PreviewUrl = PageDtoMapper.ToAssetUrl(previewPath),
			MediaUrl = PageDtoMapper.ToAssetUrl(mediaPath),
			HasPreview = !string.IsNullOrEmpty(previewPath) && File.Exists(previewPath),
			HasMedia = !string.IsNullOrEmpty(mediaPath) && File.Exists(mediaPath),
		};
	}

	public async Task<WallpaperHistoryStateDto> GetHistoryStateAsync()
	{
		WallpaperDatabase dataBase = await WallpaperHelper.GetDataBaseAsync();
		List<WallpaperHistoryItemDto> items = new List<WallpaperHistoryItemDto>();
		foreach (WallpaperHistoryEntry entry in history.Entries)
		{
			WallpaperInfo info = WallpaperHelper.FindWallpaper(dataBase, entry.Guid);
			WallpaperHistoryItemDto item = PageDtoMapper.MapHistory(entry, info);
			if (item != null)
			{
				items.Add(item);
			}
		}
		return new WallpaperHistoryStateDto
		{
			ActiveWallpaperGuid = await shell.GetActiveWallpaperGuidAsync(),
			Items = items,
		};
	}

	public Task ClearHistoryAsync()
	{
		history.Clear();
		PageServiceHub.RaiseToast("历史记录已清空", ToastKind.Success);
		return Task.CompletedTask;
	}

	private static List<WallpaperDto> MapList(IEnumerable<WallpaperInfo> infos)
	{
		if (infos == null)
		{
			return new List<WallpaperDto>();
		}
		return infos.Where((WallpaperInfo w) => w != null).Select(PageDtoMapper.Map).ToList();
	}
}
