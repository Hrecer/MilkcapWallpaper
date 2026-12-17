using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using MilkcapWallpaper.Bridge;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Core.Abstractions;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Core.Abstractions.Models;
using MilkcapWallpaper.Core.Desktop;
using MilkcapWallpaper.Desktop;
using MilkcapWallpaper.History;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Models;
using MilkcapWallpaper.PageServices;
using MilkcapWallpaper.Runtime;
using MilkcapWallpaper.Tray;
using MilkcapWallpaper.Views;
using Newtonsoft.Json;

[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.SourceAssembly)]

namespace MilkcapWallpaper;

public sealed partial class App : System.Windows.Application
{
	public static readonly string AppdataDirPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), System.Windows.Forms.Application.ProductName);

	public static readonly string ConfigFilePath = Path.Combine(AppdataDirPath, "config.json");

	public static readonly string HistoryFilePath = Path.Combine(AppdataDirPath, "wallpaper-history.json");

	private static Task<CoreWebView2Environment> webViewEnvironmentTask;

	public static Task<CoreWebView2Environment> GetWebViewEnvironmentAsync()
	{
		return webViewEnvironmentTask ??= CreateWebViewEnvironmentAsync();
	}

	private static async Task<CoreWebView2Environment> CreateWebViewEnvironmentAsync()
	{
		try
		{
			return await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppdataDirPath, "WebView2"));
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("WebView2 environment prewarm failed: " + ex, "Startup");
			return null;
		}
	}

	private readonly AtomicConfigWriter configWriter = new AtomicConfigWriter(ConfigFilePath, Encoding.Unicode);

	private readonly WallpaperHistoryStore history;

	private readonly TaskCompletionSource<bool> startupReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

	private readonly IWallpaperApplication wallpaperApplication;

	private readonly IConfigService configService;

	private readonly TrayIconManager trayIcon;

	private Task configurationLoadTask = Task.CompletedTask;

	private bool configurationLoadCompleted;

	private bool isExiting;

	private PageHostWindow pageHostWindow;

	private DispatcherTimer configTimer;

	private Task exitApplicationTask;

	public static ConfigInfo Config { get; private set; } = new ConfigInfo();

	public App()
	{
		InitializeComponent();
		wallpaperApplication = new WallpaperApplication(new AppLogger(), Dispatcher);
		WallpaperRuntime.Current = wallpaperApplication;
		configService = new ConfigService();
		history = new WallpaperHistoryStore(HistoryFilePath);
		wallpaperApplication.ManualPauseChanged += (sender, manual) => Config.ManualPauseDynamicWallpaper = manual;
		wallpaperApplication.Failed += (sender, e) => AppLogger.Logger.Debug("Wallpaper core failed: " + e.Message, "Wallpaper");
		trayIcon = new TrayIconManager(
			() => isExiting,
			() => ShowPageHostWindow(),
			() => ShowPageHostWindow(startRoute: "settings"),
			() => StopWallpaperFromHost(),
			() => ApplyLastUsedWallpaperAsync(showError: true, disableAutoStartOnError: true),
			() => ExitApplication());
	}

	public void RunApp(string[] args, bool isFirst)
	{
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		if (isFirst)
		{
			CatchException();
			_ = GetWebViewEnvironmentAsync();
			configurationLoadTask = LoadConfig();
			Startup += (sender, e) =>
			{
				_ = RunCommandAfterStartupAsync(args, isFirst: true);
			};
			try
			{
				Run();
				return;
			}
			catch (Exception ex)
			{
				AppLogger.Logger.Debug("Application Run failed: " + ex, "Startup");
				startupReady.TrySetResult(result: false);
				return;
			}
		}
		_ = RunCommandAfterStartupAsync(args, isFirst: false);
	}

	private async Task<bool> WaitForConfigurationAsync()
	{
		try
		{
			await configurationLoadTask;
			return configurationLoadCompleted;
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Initialize configuration failed: " + ex, "Configuration");
			return false;
		}
	}

	private async Task RunCommandAfterStartupAsync(string[] args, bool isFirst)
	{
		try
		{
			if (await startupReady.Task && !isExiting)
			{
				RunCommand(args, isFirst);
			}
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Run command after startup failed: " + ex, "Startup");
		}
	}

	private void RunCommand(string[] args, bool isFirst)
	{
		if (args.Length != 0)
		{
			switch (args[0])
			{
			case "-WebPage":
				if (!isFirst)
				{
					ShowPageHostWindow();
				}
				return;
			case "-WebDev":
				if (!isFirst)
				{
					ShowPageHostWindow(devMode: true);
				}
				return;
			case "-AutoStart":
				return;
			case "-RestartAfterCollapse":
				return;
			}
		}
		if (!isFirst && !Config.StartWithoutOpenMain)
		{
			ShowPageHostWindow();
		}
	}

	protected override async void OnStartup(StartupEventArgs e)
	{
		try
		{
			if (!(await WaitForConfigurationAsync()))
			{
				Shutdown();
				return;
			}
			base.OnStartup(e);
			InitializeHistory();
			CatalogLoader.SetCustomPackRoot(Config.WallpaperPackPath);
			SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
			AppLogger.Logger.Info("程序启动", "OnStartup");
			if (isExiting || Dispatcher.HasShutdownStarted)
			{
				return;
			}
			PageServiceHub.Initialize(history);
			if (!startupReady.TrySetResult(result: true))
			{
				return;
			}
			LoadViews();
			if (isExiting || Dispatcher.HasShutdownStarted)
			{
				return;
			}
			BeginAutoSaveConfig();
			await PreloadWallpaperCatalogAsync();
			Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata
			{
				DefaultValue = 60,
			});
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug($"Application startup failed: {ex}", "Startup");
			Shutdown();
		}
	}

	private async Task PreloadWallpaperCatalogAsync()
	{
		await WallpaperHelper.GetDataBaseAsync();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		isExiting = true;
		startupReady.TrySetResult(result: false);
		configTimer?.Stop();
		wallpaperApplication.Dispose();
		base.OnExit(e);
		trayIcon.Dispose();
		if (configurationLoadCompleted)
		{
			SaveConfig();
		}
		configWriter.FlushPendingWrites();
		history.FlushPendingWrites();
		SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
	}

	private void LoadViews()
	{
		if (Config.AutoSetWallpaperOnStart && history.HasEntries)
		{
			_ = ApplyLastUsedWallpaperAsync(showError: false, disableAutoStartOnError: false);
		}
		ShowPageHostWindow(Environment.GetCommandLineArgs().Any((string arg) => arg == "-WebDev"));
		trayIcon.Show(Config.ProductName, GetTrayMenuState,
			onPlay: _ => wallpaperApplication.Play(),
			onPause: _ => wallpaperApplication.Pause(WallpaperPauseKind.Manual));
	}

	private TrayMenuState GetTrayMenuState()
	{
		WallpaperStatus status = wallpaperApplication.GetStatus();
		return new TrayMenuState
		{
			IsShowing = wallpaperApplication.IsShowing,
			IsPlaying = status.IsPlaying,
			ActiveKind = status.ActiveKind,
			HasLastUsed = history.HasEntries,
		};
	}

	private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
	{
		wallpaperApplication.RefreshAfterDisplaySettingsChanged();
	}

	private async Task<bool> ApplyLastUsedWallpaperAsync(bool showError, bool disableAutoStartOnError)
	{
		WallpaperHistoryEntry lastUsed = history.LastUsed;
		if (lastUsed == null || string.IsNullOrWhiteSpace(lastUsed.Guid))
		{
			return false;
		}
		try
		{
			WallpaperInfo info = await WallpaperHelper.FindWallpaperAsync(lastUsed.Guid);
			if (info == null)
			{
				return HandleLastUsedWallpaperFailure("上次使用的壁纸在当前目录中不存在：" + (lastUsed.Name ?? lastUsed.Guid), showError, disableAutoStartOnError);
			}
			bool success = await info.SetAsWallpaperAsync(shell: PageServiceHub.Shell, config: configService, history: history, disableAutoStartOnError: false);
			if (!success)
			{
				return HandleLastUsedWallpaperFailure("无法应用上次使用的壁纸：" + (info.Name ?? info.GUID), showError, disableAutoStartOnError);
			}
			PageServiceHub.Events?.RaiseWallpaperStateChanged();
			return true;
		}
		catch (Exception ex)
		{
			return HandleLastUsedWallpaperFailure("应用上次使用的壁纸时发生错误：" + ex.Message, showError, disableAutoStartOnError);
		}
	}

	private bool HandleLastUsedWallpaperFailure(string message, bool showError, bool disableAutoStartOnError)
	{
		AppLogger.Logger.Debug("Wallpaper application failed: " + message, "Wallpaper");
		if (showError)
		{
			trayIcon.ShowError("无法启用桌面壁纸", message);
		}
		if (disableAutoStartOnError)
		{
			Config.AutoSetWallpaperOnStart = false;
			SaveConfig();
		}
		return false;
	}

	public void StopWallpaperFromHost()
	{
		wallpaperApplication.Stop(new WallpaperStopOptions());
		Config.AutoSetWallpaperOnStart = false;
		Config.ManualPauseDynamicWallpaper = false;
		SaveConfig();
		PageServiceHub.Events?.RaiseWallpaperStateChanged();
	}

	public void ShowPageHostWindow(bool devMode = false, string startRoute = null)
	{
		if (!Dispatcher.CheckAccess())
		{
			Dispatcher.Invoke(() => ShowPageHostWindow(devMode, startRoute));
			return;
		}
		bool createNew = !MilkcapWallpaper.Core.Desktop.WindowHelper.IsWindowExists(pageHostWindow) || pageHostWindow.DevMode != devMode;
		if (createNew)
		{
			PageHostWindow oldWindow = pageHostWindow;
			if (oldWindow != null)
			{
				oldWindow.Close();
			}
			pageHostWindow = new PageHostWindow(devMode, startRoute);
		}
		if (pageHostWindow.WindowState == WindowState.Minimized)
		{
			pageHostWindow.WindowState = WindowState.Normal;
		}
		bool wasHidden = !pageHostWindow.IsVisible;
		pageHostWindow.Show();
		pageHostWindow.Activate();
		if (!createNew && !string.IsNullOrWhiteSpace(startRoute))
		{
			pageHostWindow.NavigateToRoute(startRoute);
		}
		if (!createNew && wasHidden)
		{
			// 隐藏期间托盘可能切换过壁纸，重新显示时刷新页面状态。
			PageServiceHub.Events?.RaiseWallpaperStateChanged();
		}
	}

	public void ExitApplication()
	{
		if (exitApplicationTask == null || exitApplicationTask.IsCompleted)
		{
			exitApplicationTask = ExitApplicationAsync();
		}
	}

	private Task ExitApplicationAsync()
	{
		wallpaperApplication.Dispose();
		Shutdown();
		return Task.CompletedTask;
	}

	private void Restart(string argument)
	{
		SaveConfig();
		configWriter.FlushPendingWrites();
		ProcessStartInfo processStartInfo = new ProcessStartInfo
		{
			FileName = "cmd.exe",
			Arguments = "/c timeout /t 1 && \"" + System.Windows.Forms.Application.ExecutablePath + "\" \"" + argument + "\"",
			WindowStyle = ProcessWindowStyle.Hidden,
		};
		ExplorerHelper.Execute(processStartInfo);
		Environment.Exit(0);
	}

	private async Task LoadConfig()
	{
		ConfigInfo loadedConfig = configWriter.Load(ConfigInfo.DeserializeConfiguration, out _);
		Config = loadedConfig ?? new ConfigInfo();
		Config.ProductName = "奶盖壁纸";
		try
		{
			Config.IsStartup = await AutoStartHelper.IsAutoStartAsync();
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Read startup setting failed: " + ex, "Configuration");
		}
		configurationLoadCompleted = true;
	}

	private void InitializeHistory()
	{
		history.Load();
	}

	internal void SaveConfig()
	{
		if (!Dispatcher.CheckAccess())
		{
			if (!Dispatcher.HasShutdownFinished)
			{
				Dispatcher.Invoke(SaveConfig);
			}
			return;
		}
		if (!configurationLoadCompleted || !configWriter.CanSave)
		{
			return;
		}
		try
		{
			string content = JsonConvert.SerializeObject(Config, new JsonSerializerSettings
			{
				NullValueHandling = NullValueHandling.Ignore,
			});
			configWriter.SaveAsync(content);
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Save desktop configuration failed: " + ex, "Configuration");
		}
	}

	private void BeginAutoSaveConfig()
	{
		configTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(30),
		};
		configTimer.Tick += (sender, e) => SaveConfig();
		configTimer.Start();
	}

	private void CatchException()
	{
		DispatcherUnhandledException += (sender, e) =>
		{
			AppLogger.Logger.Debug("捕获UI线程内未处理异常", "Debug");
			e.Handled = true;
		};
		TaskScheduler.UnobservedTaskException += (sender, e) =>
		{
			AppLogger.Logger.Debug("捕获Task线程内未处理异常", "Debug");
			e.SetObserved();
		};
		AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
		{
			AppLogger.Logger.Debug("捕获非UI线程未处理异常", "Debug");
			if (e.IsTerminating)
			{
				AppLogger.Logger.Debug("程序发生致命错误，将终止", "Debug");
				Restart("-RestartAfterCollapse");
			}
		};
	}
}
