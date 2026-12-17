using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MilkcapWallpaper.Infrastructure.Mvvm;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Models;
using MilkcapWallpaper.Runtime;

namespace MilkcapWallpaper.ViewModels;

public sealed class WallpaperViewModel : ViewModelBase
{
	internal static WallpaperViewModel Current { get; private set; }

	// 实例由 PageServiceHub.Initialize 显式创建，确保桥接调用期间 Current 可用。
	internal static WallpaperViewModel EnsureInstance()
	{
		return Current ??= new WallpaperViewModel();
	}

	private readonly WallpaperSearch search = new WallpaperSearch();

	private readonly SemaphoreSlim switchTypeSemaphore = new SemaphoreSlim(1, 1);

	private readonly Dictionary<WallpaperType, int> selectedCategoryIndexByType = new Dictionary<WallpaperType, int>();

	private bool hasInitializedWallpaperType;

	private IEnumerable<string> categories;

	private int selectedCategoryIndex;

	private IEnumerable<WallpaperInfo> storageWallPapers;

	private bool isLoading;

	private string searchKeyword;

	private bool isSearchView;

	private bool isSearchEmpty;

	private WallpaperType wallpaperType = WallpaperType.Dynamic;

	public IEnumerable<string> Categories
	{
		get => categories;
		set => Set(ref categories, value);
	}

	public int SelectedCategoryIndex
	{
		get => selectedCategoryIndex;
		set
		{
			Set(ref selectedCategoryIndex, value);
			if (value >= 0 && hasInitializedWallpaperType)
			{
				selectedCategoryIndexByType[wallpaperType] = value;
			}
		}
	}

	public IEnumerable<WallpaperInfo> StorageWallPapers
	{
		get => storageWallPapers;
		set => Set(ref storageWallPapers, value);
	}

	public ObservableCollection<WallpaperInfo> WallPapers { get; set; }

	public bool IsLoading
	{
		get => isLoading;
		set => Set(ref isLoading, value);
	}

	public string SearchKeyword
	{
		get => searchKeyword;
		set => Set(ref searchKeyword, value);
	}

	public bool IsSearchView
	{
		get => isSearchView;
		set => Set(ref isSearchView, value);
	}

	public bool IsSearchEmpty
	{
		get => isSearchEmpty;
		set => Set(ref isSearchEmpty, value);
	}

	public WallpaperType WallpaperType
	{
		get => wallpaperType;
		set => Set(ref wallpaperType, value);
	}

	public WallpaperViewModel()
	{
		Current = this;
		WallPapers = new ObservableCollection<WallpaperInfo>();
	}

	public async Task SwitchTypeAsync(WallpaperType type)
	{
		await switchTypeSemaphore.WaitAsync();
		try
		{
			if (ViewModelBase.IsDesignMode || (hasInitializedWallpaperType && wallpaperType == type))
			{
				return;
			}
			WallpaperType = type;
			IsLoading = true;
			WallpaperDatabase dataBase = await WallpaperHelper.GetDataBaseAsync();
			if (dataBase == null)
			{
				IsLoading = false;
				return;
			}
			Categories = null;
			SelectedCategoryIndex = -1;
			List<string> list = new List<string>();
			switch (type)
			{
			case WallpaperType.Static:
				list.AddRange(dataBase.StaticCategories);
				break;
			case WallpaperType.Dynamic:
				list.AddRange(dataBase.DynamicCategories);
				break;
			}
			Categories = list;
			int fallback = list.Count > 0 ? 0 : -1;
			if (!selectedCategoryIndexByType.TryGetValue(type, out var targetCategoryIndex) || targetCategoryIndex < 0 || targetCategoryIndex >= list.Count)
			{
				targetCategoryIndex = fallback;
			}
			hasInitializedWallpaperType = true;
			selectedCategoryIndexByType[type] = targetCategoryIndex;
			SelectedCategoryIndex = targetCategoryIndex;
		}
		finally
		{
			switchTypeSemaphore.Release();
		}
	}

	public async Task SwitchCategoryAsync(int index)
	{
		if (ViewModelBase.IsDesignMode)
		{
			return;
		}
		IsLoading = true;
		WallpaperDatabase dataBase = await WallpaperHelper.GetDataBaseAsync();
		if (dataBase != null)
		{
			IEnumerable<WallpaperInfo> infos = from x in dataBase.WallpaperInfos
				where x.Type == wallpaperType
				select x;
			if (index >= 0)
			{
				infos = infos.Where((WallpaperInfo x) => x.Category == index);
			}
			else
			{
				infos = Enumerable.Empty<WallpaperInfo>();
			}
			StorageWallPapers = infos.ToList();
			WallPapers.Clear();
			foreach (WallpaperInfo item in StorageWallPapers.Take(20))
			{
				WallPapers.Add(item);
			}
		}
		IsLoading = false;
	}

	public Task ShowSearchResultsAsync(string keyword)
	{
		return search.SearchAsync(this, keyword);
	}

	internal Task CancelSearchAsync()
	{
		return search.CancelAsync(this);
	}

	public async Task RefreshAfterCacheClearAsync()
	{
		if (ViewModelBase.IsDesignMode)
		{
			return;
		}
		int index = ((SelectedCategoryIndex >= 0) ? SelectedCategoryIndex : 0);
		if (Categories == null || !Categories.Any())
		{
			await SwitchTypeAsync(WallpaperType.Dynamic);
		}
		else
		{
			await SwitchCategoryAsync(index);
		}
	}

	public async Task ReloadCatalogAsync()
	{
		if (ViewModelBase.IsDesignMode)
		{
			return;
		}
		hasInitializedWallpaperType = false;
		selectedCategoryIndexByType.Clear();
		Categories = null;
		SelectedCategoryIndex = -1;
		StorageWallPapers = new List<WallpaperInfo>();
		WallPapers.Clear();
		IsSearchView = false;
		IsSearchEmpty = false;
		SearchKeyword = "";
		await SwitchTypeAsync(WallpaperType);
		if (SelectedCategoryIndex >= 0)
		{
			await SwitchCategoryAsync(SelectedCategoryIndex);
		}
	}

	public Task LoadNextPage()
	{
		if (storageWallPapers == null)
		{
			return Task.CompletedTask;
		}
		int targetCount = Math.Min(WallPapers.Count + 20, storageWallPapers.Count());
		foreach (WallpaperInfo item in storageWallPapers)
		{
			if (!WallPapers.Any((WallpaperInfo v) => v.GUID == item.GUID))
			{
				WallPapers.Add(item);
			}
			if (WallPapers.Count >= targetCount)
			{
				break;
			}
		}
		return Task.CompletedTask;
	}
}
