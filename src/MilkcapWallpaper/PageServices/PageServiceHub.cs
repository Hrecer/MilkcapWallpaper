using MilkcapWallpaper.Bridge;
using MilkcapWallpaper.Config;
using MilkcapWallpaper.Bridge.Dto;
using MilkcapWallpaper.Bridge.Events;
using MilkcapWallpaper.Bridge.Enums;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Bridge.Services;
using MilkcapWallpaper.Bridge.Shell;
using MilkcapWallpaper.History;
using MilkcapWallpaper.ViewModels;

namespace MilkcapWallpaper.PageServices;

public static class PageServiceHub
{
	public static IPageShell Shell { get; private set; }

	public static IConfigService Config { get; private set; }

	public static PageEventSink Events { get; private set; }

	public static IWallpaperPageService Wallpaper { get; private set; }

	public static ISettingsPageService Settings { get; private set; }

	public static PageWebBridge Bridge { get; private set; }

	public static System.Windows.Window HostWindow { get; private set; }

	public static void RaiseToast(string message, ToastKind kind = ToastKind.Info, double durationSeconds = 3.0)
	{
		(Events as PageEventSink)?.RaiseToast(new PageToastEventArgs
		{
			Message = message,
			Kind = kind,
			DurationSeconds = durationSeconds,
		});
	}

	public static void Initialize(WallpaperHistoryStore history)
	{
		if (Shell != null)
		{
			return;
		}
		Config = new ConfigService();
		PageShell shell = new PageShell(Config);
		Shell = shell;
		Events = new PageEventSink();
		WallpaperViewModel.EnsureInstance();
		Wallpaper = new WallpaperPageService(shell, Config, history);
		Settings = new SettingsPageService(shell, Config);
		Bridge = new PageWebBridge(Events, Wallpaper, Settings, Shell, new ConfigStore(Config), null, System.Windows.Application.Current?.Dispatcher);
	}

	public static void BindHostWindow(System.Windows.Window window)
	{
		HostWindow = window;
		if (Bridge != null)
		{
			Bridge.SetHostWindow(new HostWindowAdapter(window));
		}
	}
}
