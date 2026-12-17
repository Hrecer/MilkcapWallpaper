using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Bridge.Shell;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Core.Abstractions.Models;
using MilkcapWallpaper.History;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Infrastructure.Mvvm;
using MilkcapWallpaper.Runtime;
using Newtonsoft.Json;

namespace MilkcapWallpaper.Models;

public sealed class WallpaperInfo : ViewModelBase
{
	public string Name { get; set; }

	public WallpaperType Type { get; set; }

	public string GUID { get; set; }

	public int Category { get; set; }

	[JsonIgnore]
	public string CategoryId { get; set; }

	[JsonIgnore]
	public string LocalPath { get; private set; }

	public async Task<bool> SetAsWallpaperAsync(IPageShell shell = null, IConfigService config = null, WallpaperHistoryStore history = null, bool disableAutoStartOnError = true)
	{
		try
		{
			await WaitForApplyingIndicatorFrameAsync();
			LocalPath = WallpaperHelper.GetBestPackPath(this);
			if (File.Exists(LocalPath))
			{
				WallpaperApplyResult result = await WallpaperRuntime.Current.ApplyAsync(WallpaperConfigurationMapper.ToRequest(this, config));
				if (!result.Succeeded)
				{
					if (disableAutoStartOnError)
					{
						config.AutoSetWallpaperOnStart = false;
						shell?.SaveConfigAsync();
					}
					return false;
				}
				history?.Record(this);
				return true;
			}
			AppLogger.Logger.Debug("Wallpaper application skipped because the local file is unavailable.", "Wallpaper");
			return false;
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug($"Wallpaper application failed: {ex}", "Wallpaper");
			return false;
		}
	}

	private static async Task WaitForApplyingIndicatorFrameAsync()
	{
		await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
		{
		}, DispatcherPriority.DataBind);
		await Task.WhenAny(WaitForNextRenderFrameAsync(), Task.Delay(120));
	}

	private static Task WaitForNextRenderFrameAsync()
	{
		TaskCompletionSource<bool> renderFrame = new TaskCompletionSource<bool>();
		EventHandler handler = null;
		handler = (object sender, EventArgs args) =>
		{
			CompositionTarget.Rendering -= handler;
			renderFrame.TrySetResult(result: true);
		};
		CompositionTarget.Rendering += handler;
		return renderFrame.Task;
	}
}
