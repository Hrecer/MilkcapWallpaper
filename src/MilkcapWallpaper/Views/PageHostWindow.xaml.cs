using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using MilkcapWallpaper.Bridge;
using MilkcapWallpaper.Desktop;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.PageServices;
using MilkcapWallpaper.Runtime;

namespace MilkcapWallpaper.Views;

public sealed partial class PageHostWindow : Window
{
	private SplashWindow splash;

	private DispatcherTimer splashTimeout;

	private readonly string initialRoute;

	private string pendingRoute;

	private bool pageReady;

	public bool DevMode { get; }

	public PageHostWindow(bool devMode = false, string initialRoute = null)
	{
		DevMode = devMode;
		this.initialRoute = NormalizeRoute(initialRoute);
		InitializeComponent();
		ResizeMode = ResizeMode.CanResize;
		Loaded += OnLoaded;
		Closed += delegate
		{
			HideSplash();
			PageServiceHub.Bridge?.Detach();
		};
	}

	private void ShowSplash()
	{
		if (splash != null)
		{
			return;
		}
		splash = new SplashWindow();
		splash.ShowFor(this);
		splashTimeout = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(20),
		};
		splashTimeout.Tick += (_, _) => HideSplash();
		splashTimeout.Start();
	}

	private void HideSplash()
	{
		splashTimeout?.Stop();
		splashTimeout = null;
		if (splash != null)
		{
			splash.Close();
			splash = null;
		}
	}

	private async void OnLoaded(object sender, RoutedEventArgs e)
	{
		try
		{
			ShowSplash();
			if (!WebView2Helper.IsRuntimeInstalled())
			{
				HideSplash();
				MessageBox.Show("未检测到 WebView2 运行时，无法打开 Web 页面宿主。", "奶盖壁纸");
				Close();
				return;
			}
			CoreWebView2Environment environment = await App.GetWebViewEnvironmentAsync();
			if (environment == null)
			{
				HideSplash();
				MessageBox.Show("WebView2 环境初始化失败，无法打开 Web 页面宿主。", "奶盖壁纸");
				Close();
				return;
			}
			await web.EnsureCoreWebView2Async(environment);
			CoreWebView2 core = web.CoreWebView2;
			string wwwroot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot");
			if (Directory.Exists(wwwroot))
			{
				core.SetVirtualHostNameToFolderMapping(WebHostNames.PageHost, wwwroot, CoreWebView2HostResourceAccessKind.DenyCors);
			}
			else if (!DevMode)
			{
				HideSplash();
				AppLogger.Logger.Debug("Page host assets missing: " + wwwroot, "PageHost");
				MessageBox.Show("未找到页面资源目录：" + wwwroot + "\n请在 src/MilkcapWallpaper.Web 执行 npm run build 后重新构建项目。", "奶盖壁纸");
				Close();
				return;
			}
			string packRoot = WallpaperHelper.PackRoot;
			if (!string.IsNullOrWhiteSpace(packRoot) && Directory.Exists(packRoot))
			{
				core.SetVirtualHostNameToFolderMapping(WebHostNames.AssetHost, packRoot, CoreWebView2HostResourceAccessKind.DenyCors);
			}
			core.NavigationStarting += (object s, CoreWebView2NavigationStartingEventArgs args) =>
			{
				if (args.Uri == "about:blank")
				{
					return;
				}
				Uri target = new Uri(args.Uri);
				bool allowed = target.Host == WebHostNames.PageHost || target.Host == WebHostNames.AssetHost
					|| (DevMode && target.Host == WebHostNames.DevHost && target.Port == WebHostNames.DevPort);
				if (!allowed)
				{
					args.Cancel = true;
					return;
				}
				pageReady = false;
			};
			core.Settings.AreDefaultContextMenusEnabled = false;
			core.NavigationCompleted += (object s, CoreWebView2NavigationCompletedEventArgs args) =>
			{
				if (args.IsSuccess)
				{
					HideSplash();
					pageReady = true;
					PageServiceHub.Bridge?.NotifyReady();
					string route = pendingRoute;
					pendingRoute = null;
					if (!string.IsNullOrEmpty(route))
					{
						NavigateInPage(route);
					}
				}
			};
			core.ProcessFailed += (object s, CoreWebView2ProcessFailedEventArgs args) => HideSplash();
			PageServiceHub.BindHostWindow(this);
			PageServiceHub.Bridge.Attach(core);
			string baseUrl = DevMode ? $"http://{WebHostNames.DevHost}:{WebHostNames.DevPort}/" : $"https://{WebHostNames.PageHost}/{WebHostNames.IndexPage}";
			string routeToOpen = pendingRoute ?? initialRoute;
			pendingRoute = null;
			string hash = string.IsNullOrEmpty(routeToOpen) ? "" : "#/" + routeToOpen;
			core.Navigate(baseUrl + hash);
		}
		catch (Exception ex)
		{
			HideSplash();
			AppLogger.Logger.Debug("Page host startup failed: " + ex, "PageHost");
			MessageBox.Show("Web 页面宿主启动失败：" + ex.Message, "奶盖壁纸");
			Close();
		}
	}

	public void NavigateToRoute(string route)
	{
		string normalized = NormalizeRoute(route);
		if (string.IsNullOrEmpty(normalized))
		{
			return;
		}
		if (!Dispatcher.CheckAccess())
		{
			Dispatcher.BeginInvoke(new Action(() => NavigateToRoute(normalized)));
			return;
		}
		if (pageReady && web.CoreWebView2 != null)
		{
			NavigateInPage(normalized);
		}
		else
		{
			pendingRoute = normalized;
		}
	}

	private async void NavigateInPage(string route)
	{
		CoreWebView2 core = web.CoreWebView2;
		if (core == null)
		{
			return;
		}
		try
		{
			string escaped = route.Replace("\\", "\\\\").Replace("'", "\\'");
			await core.ExecuteScriptAsync("window.location.hash = '#/" + escaped + "';");
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Navigate page failed: " + ex.Message, "PageHost");
		}
	}

	private static string NormalizeRoute(string route)
	{
		if (string.IsNullOrWhiteSpace(route))
		{
			return null;
		}
		return route.Trim().TrimStart('#', '/');
	}
}
