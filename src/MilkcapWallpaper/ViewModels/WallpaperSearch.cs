using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Models;
using MilkcapWallpaper.Runtime;

namespace MilkcapWallpaper.ViewModels;

internal sealed class WallpaperSearch
{
	public async Task SearchAsync(WallpaperViewModel vm, string keyword)
	{
		vm.SearchKeyword = keyword;
		vm.IsSearchView = true;
		vm.ReleaseAllPreviews();
		vm.IsLoading = true;
		WallpaperDatabase dataBase = await WallpaperHelper.GetDataBaseAsync();
		vm.WallPapers.Clear();
		List<WallpaperInfo> searchResults = dataBase?.WallpaperInfos
			.Where((WallpaperInfo x) => x.Type == vm.WallpaperType && x.Name != null && x.Name.Contains(keyword))
			.ToList() ?? new List<WallpaperInfo>();
		vm.StorageWallPapers = new ObservableCollection<WallpaperInfo>(searchResults);
		vm.IsSearchEmpty = !vm.StorageWallPapers.Any();
		FillVisiblePage(vm);
		vm.IsLoading = false;
		await vm.LoadNewPagePreviewsAsync(0);
	}

	public async Task CancelAsync(WallpaperViewModel vm)
	{
		vm.SearchKeyword = string.Empty;
		vm.IsSearchView = false;
		vm.IsSearchEmpty = false;
		await vm.SwitchCategoryAsync(vm.SelectedCategoryIndex);
	}

	private static void FillVisiblePage(WallpaperViewModel vm)
	{
		int index = 0;
		foreach (WallpaperInfo item in vm.StorageWallPapers)
		{
			if (!vm.WallPapers.Any((WallpaperInfo v) => v.GUID == item.GUID))
			{
				vm.WallPapers.Add(item);
				index++;
			}
			if (index >= 20 || vm.WallPapers.Count == vm.StorageWallPapers.Count())
			{
				break;
			}
		}
	}
}
