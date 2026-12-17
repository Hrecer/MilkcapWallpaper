using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Threading;
using MilkcapWallpaper.Core.Abstractions;
using MilkcapWallpaper.Core.Abstractions.Events;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Core.Abstractions.Models;
using MilkcapWallpaper.Core.Desktop.Media;

namespace MilkcapWallpaper.Core.Desktop;

public sealed class WallpaperApplication : IWallpaperApplication
{
	private readonly Dispatcher dispatcher;

	private readonly SemaphoreSlim applySemaphore = new SemaphoreSlim(1, 1);

	private readonly Dictionary<string, WallpaperWindow> views = new Dictionary<string, WallpaperWindow>(StringComparer.OrdinalIgnoreCase);

	private readonly DesktopStateMonitor monitor;

	private readonly DispatcherTimer autoPauseTimer;

	private CancellationTokenSource displayRefreshCts;

	private CancellationTokenSource explorerRefreshCts;

	private WallpaperApplyRequest currentRequest;

	private WallpaperRuntimeSettings settings = new WallpaperRuntimeSettings();

	private int version;

	private bool autoPaused;

	private bool disposed;

	public event EventHandler<WallpaperFailedEventArgs> Failed;

	public event EventHandler<bool> ManualPauseChanged;

	public WallpaperApplication(ILogSink log = null, Dispatcher dispatcher = null)
	{
		Logger.Sink = log;
		this.dispatcher = dispatcher ?? System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
		monitor = new DesktopStateMonitor();
		monitor.ExplorerRestarted += (sender, e) => RefreshAfterExplorerRestarted();
		monitor.WindowFullScreenToggled += (sender, e) => UpdateAutoPause();
		autoPauseTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(1500),
		};
		autoPauseTimer.Tick += (sender, e) => UpdateAutoPause();
	}

	public bool IsShowing => OnUi(() => views.Count > 0 && views.Values.All((WallpaperWindow view) => view.IsVisible));

	public WallpaperStatus GetStatus() => OnUi(CreateStatus);

	public Task<WallpaperApplyResult> ApplyAsync(WallpaperApplyRequest request) => OnUiAsync(() => ApplyCoreAsync(request, restartExisting: true));

	public void Stop(WallpaperStopOptions options)
	{
		OnUi(() =>
		{
			Interlocked.Increment(ref version);
			displayRefreshCts?.Cancel();
			explorerRefreshCts?.Cancel();
			StopAutoPause(resumeAutomatically: false);
			CloseViews(options == null || options.RefreshDesktop);
			currentRequest = null;
		});
	}

	public void Play()
	{
		if (currentRequest == null || currentRequest.Kind != WallpaperKind.Dynamic)
		{
			return;
		}
		OnUi(() =>
		{
			foreach (WallpaperWindow view in views.Values.ToList())
			{
				view.Play();
			}
		});
	}

	public void Pause(WallpaperPauseKind kind)
	{
		if (currentRequest == null || currentRequest.Kind != WallpaperKind.Dynamic)
		{
			return;
		}
		OnUi(() =>
		{
			foreach (WallpaperWindow view in views.Values.ToList())
			{
				if (kind == WallpaperPauseKind.Manual)
				{
					view.Pause(true);
				}
				else
				{
					view.PauseAutomatically();
				}
			}
		});
	}

	public void UpdateRuntimeSettings(WallpaperRuntimeSettings newSettings)
	{
		OnUi(() =>
		{
			settings = CopySettings(newSettings);
			if (currentRequest != null)
			{
				currentRequest.Settings = settings;
			}
			foreach (WallpaperWindow view in views.Values.ToList())
			{
				view.Settings = settings;
			}
			bool shouldRestart = currentRequest != null
				&& currentRequest.Kind == WallpaperKind.Dynamic
				&& views.Count > 0;
			if (shouldRestart)
			{
				_ = ApplyCoreAsync(currentRequest, restartExisting: true);
			}
			else
			{
				UpdateAutoPauseMonitoring();
			}
		});
	}

	public void RefreshAfterDisplaySettingsChanged()
	{
		if (disposed)
		{
			return;
		}
		displayRefreshCts?.Cancel();
		CancellationTokenSource refresh = new CancellationTokenSource();
		displayRefreshCts = refresh;
		_ = RefreshDisplayAsync(refresh);
	}

	public void RefreshAfterExplorerRestarted()
	{
		if (disposed || currentRequest == null)
		{
			return;
		}
		explorerRefreshCts?.Cancel();
		CancellationTokenSource refresh = new CancellationTokenSource();
		explorerRefreshCts = refresh;
		_ = RefreshAfterExplorerRestartedAsync(refresh);
	}

	private async Task RefreshAfterExplorerRestartedAsync(CancellationTokenSource refresh)
	{
		try
		{
			await Task.Delay(1200, refresh.Token).ConfigureAwait(true);
			if (!refresh.IsCancellationRequested && !disposed && currentRequest != null)
			{
				await ApplyAsync(currentRequest).ConfigureAwait(true);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.Debug("Refresh wallpaper after explorer restart failed: " + ex.Message, "DynamicWallpaper");
		}
		finally
		{
			if (explorerRefreshCts == refresh)
			{
				explorerRefreshCts = null;
			}
			refresh.Dispose();
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		Stop(new WallpaperStopOptions { RefreshDesktop = true });
		disposed = true;
		displayRefreshCts?.Cancel();
		displayRefreshCts?.Dispose();
		displayRefreshCts = null;
		explorerRefreshCts?.Cancel();
		explorerRefreshCts?.Dispose();
		explorerRefreshCts = null;
		monitor.Dispose();
		applySemaphore.Dispose();
	}

	private async Task<WallpaperApplyResult> ApplyCoreAsync(WallpaperApplyRequest request, bool restartExisting)
	{
		int showVersion = Interlocked.Increment(ref version);
		await applySemaphore.WaitAsync().ConfigureAwait(true);
		try
		{
			if (showVersion != Volatile.Read(ref version) || disposed)
			{
				return Fail("壁纸应用已被更新的请求取消。");
			}
			if (request == null || string.IsNullOrWhiteSpace(request.MediaPath) || !File.Exists(request.MediaPath))
			{
				return Fail("壁纸媒体文件不存在：" + request?.MediaPath);
			}
			currentRequest = CloneRequest(request);
			settings = CopySettings(request.Settings);
			currentRequest.Settings = settings;

			if (currentRequest.Kind == WallpaperKind.Dynamic && !VlcRuntime.TryInitialize(out string errorMessage))
			{
				return Fail(errorMessage);
			}

			List<Screen> screens = Screen.AllScreens.ToList();
			HashSet<string> screenKeys = new HashSet<string>(screens.Select(GetWallpaperScreenKey).Where((string key) => !string.IsNullOrWhiteSpace(key)), StringComparer.OrdinalIgnoreCase);
			RemoveViewsForMissingScreens(screenKeys);

			bool allApplied = screens.Count > 0;
			foreach (Screen screen in screens)
			{
				string screenKey = GetWallpaperScreenKey(screen);
				if (string.IsNullOrWhiteSpace(screenKey))
				{
					allApplied = false;
					continue;
				}
				if (!views.TryGetValue(screenKey, out WallpaperWindow view) || !WindowHelper.IsWindowExists(view))
				{
					view = new WallpaperWindow
					{
						Screen = screen,
					};
					view.ManualPauseChanged += (sender, manual) =>
					{
						settings.ManualPause = manual;
						ManualPauseChanged?.Invoke(this, manual);
					};
					views[screenKey] = view;
				}
				view.Screen = screen;
				view.Kind = currentRequest.Kind;
				view.MediaPath = currentRequest.MediaPath;
				view.Settings = settings;
				bool restart = restartExisting || !view.IsVisible || !view.IsShowingWallpaperPath(currentRequest.MediaPath);
				if (!view.RefreshScreen(screen, forceDesktopLayer: true))
				{
					allApplied = false;
					continue;
				}
				if (restart)
				{
					if (!view.ShowWallpaper())
					{
						allApplied = false;
					}
				}
				else
				{
					view.RefreshVideoLayout();
				}
			}

			UpdateAutoPauseMonitoring();
			return new WallpaperApplyResult { Succeeded = allApplied };
		}
		catch (Exception ex)
		{
			Logger.Debug("Wallpaper application failed: " + ex, "Wallpaper");
			Failed?.Invoke(this, new WallpaperFailedEventArgs { Message = ex.Message });
			return Fail(ex.Message);
		}
		finally
		{
			applySemaphore.Release();
		}
	}

	private async Task RefreshDisplayAsync(CancellationTokenSource refresh)
	{
		try
		{
			await Task.Delay(1200, refresh.Token).ConfigureAwait(true);
			if (disposed || displayRefreshCts != refresh || currentRequest == null)
			{
				return;
			}
			bool hadViews = views.Count > 0;
			bool shouldPlay = views.Values.Any((WallpaperWindow view) => view.IsPlaying);
			bool manualPause = settings.ManualPause;
			await ApplyCoreAsync(currentRequest, restartExisting: false).ConfigureAwait(true);
			await Task.Delay(1000, refresh.Token).ConfigureAwait(true);
			foreach (WallpaperWindow view in views.Values.ToList())
			{
				if (WindowHelper.IsWindowExists(view))
				{
					view.ResolutionAware();
					view.RefreshVideoLayout();
				}
			}
			if (currentRequest.Kind == WallpaperKind.Dynamic && (manualPause || (hadViews && !shouldPlay)))
			{
				Pause(WallpaperPauseKind.Manual);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex)
		{
			Logger.Debug("Refresh wallpaper after display change failed: " + ex, "Wallpaper");
		}
		finally
		{
			if (displayRefreshCts == refresh)
			{
				displayRefreshCts = null;
			}
			refresh.Dispose();
		}
	}

	private void UpdateAutoPauseMonitoring()
	{
		bool needed = currentRequest != null
			&& currentRequest.Kind == WallpaperKind.Dynamic
			&& views.Count > 0
			&& (settings.AutoPauseWhenFullScreen || settings.AutoPauseWhenMaximized);
		if (needed)
		{
			autoPauseTimer.Start();
			UpdateAutoPause();
		}
		else
		{
			StopAutoPause(resumeAutomatically: true);
		}
	}

	private void UpdateAutoPause()
	{
		if (currentRequest == null || currentRequest.Kind != WallpaperKind.Dynamic || views.Count == 0 || settings.ManualPause)
		{
			autoPaused = false;
			return;
		}
		bool fullScreen = settings.AutoPauseWhenFullScreen && WindowHelper.IsForegroundWindowFullScreen();
		bool maximized = settings.AutoPauseWhenMaximized && WindowHelper.IsAnyWindowMaximized();
		if (fullScreen || maximized)
		{
			if (!autoPaused)
			{
				autoPaused = true;
				foreach (WallpaperWindow view in views.Values.ToList())
				{
					view.PauseAutomatically();
				}
			}
		}
		else if (autoPaused)
		{
			autoPaused = false;
			foreach (WallpaperWindow view in views.Values.ToList())
			{
				view.Play();
			}
		}
	}

	private void StopAutoPause(bool resumeAutomatically)
	{
		autoPauseTimer.Stop();
		if (resumeAutomatically && autoPaused && !settings.ManualPause)
		{
			foreach (WallpaperWindow view in views.Values.ToList())
			{
				view.Play();
			}
		}
		autoPaused = false;
	}

	private void CloseViews(bool refreshDesktop)
	{
		bool hadViews = views.Count > 0;
		foreach (WallpaperWindow view in views.Values.ToList())
		{
			try
			{
				view.CloseWallpaper(refreshDesktop: false);
			}
			catch (Exception ex)
			{
				Logger.Debug("Close wallpaper window failed: " + ex.Message, "Wallpaper");
			}
		}
		views.Clear();
		if (refreshDesktop && hadViews)
		{
			WindowHelper.RefreshDesktopAfterWallpaperOverlayClose();
		}
	}

	private void RemoveViewsForMissingScreens(HashSet<string> screenKeys)
	{
		foreach (KeyValuePair<string, WallpaperWindow> item in views.ToList())
		{
			if (!screenKeys.Contains(item.Key) || !WindowHelper.IsWindowExists(item.Value))
			{
				if (WindowHelper.IsWindowExists(item.Value))
				{
					item.Value.CloseWallpaper(refreshDesktop: false);
				}
				views.Remove(item.Key);
			}
		}
	}

	private WallpaperStatus CreateStatus()
	{
		return new WallpaperStatus
		{
			IsPlaying = views.Values.Any((WallpaperWindow view) => view.IsPlaying),
			ActiveId = currentRequest?.Id,
			ActiveKind = currentRequest?.Kind,
		};
	}

	private WallpaperApplyResult Fail(string message)
	{
		Logger.Debug(message, "Wallpaper");
		Failed?.Invoke(this, new WallpaperFailedEventArgs { Message = message });
		return new WallpaperApplyResult { Succeeded = false, ErrorMessage = message };
	}

	private static string GetWallpaperScreenKey(Screen screen)
	{
		if (screen == null)
		{
			return null;
		}
		if (!string.IsNullOrWhiteSpace(screen.DeviceName))
		{
			return screen.DeviceName;
		}
		System.Drawing.Rectangle bounds = screen.Bounds;
		return $"{bounds.Left},{bounds.Top},{bounds.Width},{bounds.Height}";
	}

	private static WallpaperApplyRequest CloneRequest(WallpaperApplyRequest request)
	{
		return new WallpaperApplyRequest
		{
			Id = request.Id,
			Title = request.Title,
			Kind = request.Kind,
			MediaPath = request.MediaPath,
			Settings = CopySettings(request.Settings),
		};
	}

	private static WallpaperRuntimeSettings CopySettings(WallpaperRuntimeSettings source)
	{
		if (source == null)
		{
			return new WallpaperRuntimeSettings();
		}
		return new WallpaperRuntimeSettings
		{
			Loop = source.Loop,
			Mute = source.Mute,
			KeepScreenOn = source.KeepScreenOn,
			AutoPauseWhenFullScreen = source.AutoPauseWhenFullScreen,
			AutoPauseWhenMaximized = source.AutoPauseWhenMaximized,
			ManualPause = source.ManualPause,
		};
	}

	private T OnUi<T>(Func<T> action)
	{
		if (dispatcher.CheckAccess())
		{
			return action();
		}
		return dispatcher.Invoke(action);
	}

	private void OnUi(Action action)
	{
		if (dispatcher.CheckAccess())
		{
			action();
			return;
		}
		dispatcher.Invoke(action);
	}

	private async Task<T> OnUiAsync<T>(Func<Task<T>> action)
	{
		if (dispatcher.CheckAccess())
		{
			return await action().ConfigureAwait(true);
		}
		return await dispatcher.InvokeAsync(action).Task.Unwrap().ConfigureAwait(true);
	}
}
