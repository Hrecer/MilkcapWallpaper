using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Win32;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Bridge.Dto;
using MilkcapWallpaper.Bridge.Events;
using MilkcapWallpaper.Bridge.Enums;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Bridge.Services;
using MilkcapWallpaper.Bridge.Shell;
using MilkcapWallpaper.Desktop;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Runtime;
using MilkcapWallpaper.ViewModels;

namespace MilkcapWallpaper.PageServices;

public sealed class SettingsPageService : ISettingsPageService
{
	private static readonly string[] WebViewCacheDirectories =
	{
		Path.Combine("EBWebView", "Default", "Cache"),
		Path.Combine("EBWebView", "Default", "Code Cache"),
		Path.Combine("EBWebView", "Default", "GPUCache"),
		Path.Combine("EBWebView", "Default", "DawnGraphiteCache"),
		Path.Combine("EBWebView", "Default", "DawnWebGPUCache"),
		Path.Combine("EBWebView", "GrShaderCache"),
		Path.Combine("EBWebView", "Default", "Service Worker", "CacheStorage"),
		Path.Combine("EBWebView", "Default", "Service Worker", "ScriptCache"),
	};

	private readonly IPageShell shell;

	private readonly IConfigService config;

	public SettingsPageService(IPageShell shell, IConfigService config)
	{
		this.shell = shell;
		this.config = config;
	}

	public async Task<bool> CheckAutoStartAsync()
	{
		config.IsStartup = await AutoStartHelper.IsAutoStartAsync();
		return config.IsStartup;
	}

	public async Task SetAutoStartAsync(bool enable)
	{
		await AutoStartHelper.SetAutoStartAsync(enable, config);
		config.IsStartup = await AutoStartHelper.IsAutoStartAsync();
	}

	public Task<WallpaperCacheStateDto> GetWallpaperCacheStateAsync()
	{
		return Task.Run(() => new WallpaperCacheStateDto
		{
			SizeBytes = AppLogger.Logger.GetTotalBytes() + GetWebViewCacheSizeBytes(),
		});
	}

	public async Task ClearWallpaperCacheAsync()
	{
		try
		{
			await ClearCacheAndLogsAsync();
			PageServiceHub.RaiseToast("缓存和日志已清除", ToastKind.Success);
		}
		catch (Exception ex)
		{
			PageServiceHub.RaiseToast("清除缓存和日志失败：" + ex.Message, ToastKind.Error);
			throw;
		}
	}

	public Task<WallpaperPackStateDto> GetWallpaperPackStateAsync()
	{
		return Task.FromResult(BuildWallpaperPackState());
	}

	public async Task<WallpaperPackStateDto> ChooseWallpaperPackPathAsync()
	{
		string initialDirectory = WallpaperHelper.PackRoot;
		if (string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory))
		{
			initialDirectory = null;
		}
		string selected = PickFolder(initialDirectory);
		if (string.IsNullOrWhiteSpace(selected))
		{
			return BuildWallpaperPackState();
		}
		selected = Path.GetFullPath(selected);
		if (!File.Exists(Path.Combine(selected, "taxonomy.json")))
		{
			PageServiceHub.RaiseToast("所选目录无效：请选择包含 taxonomy.json 的 MilkcapWallpaper 文件夹", ToastKind.Error);
			return BuildWallpaperPackState();
		}
		config.WallpaperPackPath = selected;
		await shell.SaveConfigAsync();
		await ApplyWallpaperPackAsync(selected);
		PageServiceHub.RaiseToast("壁纸目录已更新", ToastKind.Success);
		return BuildWallpaperPackState();
	}

	public Task<DynamicWallpaperSettingsDto> GetDynamicWallpaperSettingsAsync()
	{
		return Task.FromResult(new DynamicWallpaperSettingsDto
		{
			AutoPauseWhenFullScreen = config.AutoPauseWhenFullScreen,
			AutoPauseWhenMaximized = config.AutoPauseWhenMaximized,
			EnableAutoSleep = config.EnableDynamicWallpaperAutoSleep
		});
	}

	public Task SetDynamicWallpaperSettingsAsync(DynamicWallpaperSettingsDto settings)
	{
		if (settings == null)
		{
			return Task.CompletedTask;
		}
		config.AutoPauseWhenFullScreen = settings.AutoPauseWhenFullScreen;
		config.AutoPauseWhenMaximized = settings.AutoPauseWhenMaximized;
		config.EnableDynamicWallpaperAutoSleep = settings.EnableAutoSleep;
		shell.ApplyDynamicWallpaperSettingsAsync();
		shell.SaveConfigAsync();
		return Task.CompletedTask;
	}

	public Task<GeneralSettingsDto> GetGeneralStateAsync()
	{
		return Task.FromResult(new GeneralSettingsDto
		{
			StartWithoutOpenMain = config.StartWithoutOpenMain
		});
	}

	public Task SetGeneralFieldAsync(string field, object value)
	{
		if (string.IsNullOrEmpty(field))
		{
			return Task.CompletedTask;
		}
		switch (field)
		{
		case "startWithoutOpenMain":
			config.StartWithoutOpenMain = ToBool(value);
			break;
		default:
			return Task.CompletedTask;
		}
		shell.SaveConfigAsync();
		return Task.CompletedTask;
	}

	private static bool ToBool(object value)
	{
		if (value is bool flag)
		{
			return flag;
		}
		return bool.TryParse(value?.ToString(), out bool parsed) && parsed;
	}

	private WallpaperPackStateDto BuildWallpaperPackState()
	{
		string path = WallpaperHelper.PackRoot;
		return new WallpaperPackStateDto
		{
			Path = path ?? "",
			IsValid = !string.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path, "taxonomy.json")),
		};
	}

	private static string PickFolder(string initialDirectory)
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = "选择 MilkcapWallpaper 文件夹",
			Multiselect = false,
		};
		if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
		{
			dialog.InitialDirectory = initialDirectory;
		}
		System.Windows.Window owner = PageServiceHub.HostWindow;
		bool? result = owner != null && owner.IsLoaded ? dialog.ShowDialog(owner) : dialog.ShowDialog();
		return result == true ? dialog.FolderName : null;
	}

	private static async Task ApplyWallpaperPackAsync(string customPath)
	{
		CatalogLoader.SetCustomPackRoot(customPath);
		CatalogLoader.Reset();
		WallpaperHelper.ResetCache();
		string packRoot = WallpaperHelper.PackRoot;
		if (!string.IsNullOrWhiteSpace(packRoot) && File.Exists(Path.Combine(packRoot, "taxonomy.json")))
		{
			PageServiceHub.Bridge?.RemapAssetHost(WebHostNames.AssetHost, packRoot);
		}
		WallpaperViewModel viewModel = WallpaperViewModel.Current;
		if (viewModel != null)
		{
			await viewModel.ReloadCatalogAsync();
		}
		PageServiceHub.Bridge?.ReloadPage();
	}

	private static async Task ClearCacheAndLogsAsync()
	{
		WallpaperViewModel viewModel = WallpaperViewModel.Current;
		if (viewModel != null)
		{
			viewModel.ReleaseCachedPreviews();
			_ = viewModel.RefreshAfterCacheClearAsync();
		}
		try
		{
			if (PageServiceHub.Bridge != null)
			{
				await PageServiceHub.Bridge.ClearWebViewCacheAsync();
			}
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Clear WebView2 cache failed: " + ex.Message, "Configuration");
		}
		ClearWebViewCacheDirectories();
		AppLogger.Logger.ClearLogs();
	}

	private static long GetWebViewCacheSizeBytes()
	{
		string webviewRoot = Path.Combine(App.AppdataDirPath, "WebView2");
		long total = 0;
		foreach (string relative in WebViewCacheDirectories)
		{
			total += GetDirectoryBytes(Path.Combine(webviewRoot, relative));
		}
		return total;
	}

	private static long GetDirectoryBytes(string directory)
	{
		try
		{
			if (!Directory.Exists(directory))
			{
				return 0;
			}
			long total = 0;
			foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
			{
				try
				{
					total += new FileInfo(file).Length;
				}
				catch
				{
				}
			}
			return total;
		}
		catch
		{
			return 0;
		}
	}

	private static void ClearWebViewCacheDirectories()
	{
		string webviewRoot = Path.Combine(App.AppdataDirPath, "WebView2");
		foreach (string relative in WebViewCacheDirectories)
		{
			DeleteDirectoryContents(Path.Combine(webviewRoot, relative));
		}
	}

	private static void DeleteDirectoryContents(string directory)
	{
		try
		{
			if (!Directory.Exists(directory))
			{
				return;
			}
			foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
			{
				try
				{
					File.Delete(file);
				}
				catch
				{
				}
			}
			foreach (string sub in Directory.GetDirectories(directory))
			{
				try
				{
					Directory.Delete(sub, recursive: true);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}
}
