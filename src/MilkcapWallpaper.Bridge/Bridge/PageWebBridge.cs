using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using MilkcapWallpaper.Bridge.Dto;
using MilkcapWallpaper.Bridge.Events;
using MilkcapWallpaper.Bridge.Enums;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Bridge.Services;
using MilkcapWallpaper.Bridge.Shell;

namespace MilkcapWallpaper.Bridge;

// 协议：{ id, method, params } 进；{ id, ok, result|error } 出；{ event, data } 为后端推送
// JSON 键统一 camelCase
public sealed class PageWebBridge
{
	private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
	{
		ContractResolver = new CamelCasePropertyNamesContractResolver(),
		Converters = { new StringEnumConverter(new CamelCaseNamingStrategy()) }
	};

	private readonly PageEventSink events;

	private readonly IWallpaperPageService wallpaperService;

	private readonly ISettingsPageService settingsService;

	private readonly IPageShell shell;

	private readonly IConfigStore config;

	private IHostWindow hostWindow;

	private readonly Dispatcher dispatcher;

	private CoreWebView2 core;

	private readonly Dictionary<string, Func<JObject, Task<object>>> commands;

	public PageWebBridge(
		PageEventSink events,
		IWallpaperPageService wallpaperService,
		ISettingsPageService settingsService,
		IPageShell shell,
		IConfigStore config,
		IHostWindow hostWindow,
		Dispatcher dispatcher = null)
	{
		this.events = events;
		this.wallpaperService = wallpaperService;
		this.settingsService = settingsService;
		this.shell = shell;
		this.config = config;
		this.hostWindow = hostWindow;
		this.dispatcher = dispatcher ?? Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
		commands = BuildCommands();
	}

	public void SetHostWindow(IHostWindow window)
	{
		hostWindow = window;
	}

	public void Attach(CoreWebView2 coreWebView2)
	{
		if (core != null)
		{
			Detach();
		}
		core = coreWebView2;
		core.WebMessageReceived += OnWebMessageReceived;
		events.Toast += OnToast;
		events.WallpaperStateChanged += OnWallpaperStateChanged;
	}

	public void NotifyReady()
	{
		Post(new
		{
			@event = "ready"
		});
	}

	public void Detach()
	{
		if (core != null)
		{
			core.WebMessageReceived -= OnWebMessageReceived;
			core = null;
		}
		events.Toast -= OnToast;
		events.WallpaperStateChanged -= OnWallpaperStateChanged;
	}

	public async Task ClearWebViewCacheAsync()
	{
		CoreWebView2 target = core;
		if (target == null)
		{
			return;
		}
		await target.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.DiskCache | CoreWebView2BrowsingDataKinds.CacheStorage);
	}

	public void RemapAssetHost(string host, string folder)
	{
		CoreWebView2 target = core;
		if (target == null || string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
		{
			return;
		}
		target.SetVirtualHostNameToFolderMapping(host, folder, CoreWebView2HostResourceAccessKind.DenyCors);
	}

	public void ReloadPage()
	{
		core?.Reload();
	}

	private void OnWebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
		dispatcher.InvokeAsync(async () =>
		{
			try
			{
				await HandleAsync(e.WebMessageAsJson);
			}
			catch (Exception ex)
			{
				PostError(null, ex);
			}
		});
	}

	private async Task HandleAsync(string json)
	{
		JObject message;
		try
		{
			message = JsonConvert.DeserializeObject<JObject>(json);
		}
		catch
		{
			return;
		}
		long? id = message?["id"]?.Value<long>();
		string method = message?["method"]?.Value<string>();
		if (string.IsNullOrEmpty(method))
		{
			return;
		}
		JObject p = message["params"] as JObject;
		try
		{
			object result = await DispatchAsync(method, p);
			Post(new
			{
				id,
				ok = true,
				result
			});
		}
		catch (Exception ex)
		{
			Post(new
			{
				id,
				ok = false,
				error = new
				{
					message = ex.Message,
					type = ex.GetType().Name
				}
			});
		}
	}

	private async Task<object> DispatchAsync(string method, JObject p)
	{
		if (commands.TryGetValue(method, out var handler))
		{
			return await handler(p);
		}
		throw new InvalidOperationException("Unknown bridge method: " + method);
	}

	private Dictionary<string, Func<JObject, Task<object>>> BuildCommands()
	{
		return new Dictionary<string, Func<JObject, Task<object>>>(StringComparer.Ordinal)
		{
			["debug.ping"] = _ => Task.FromResult<object>(new
			{
				pong = true,
				time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
			}),
			["debug.fireTestEvent"] = _ =>
			{
				events.RaiseToast(new PageToastEventArgs
				{
					Message = "来自后端的测试推送事件",
					Kind = ToastKind.Success,
					DurationSeconds = 3.0,
				});
				return Task.FromResult<object>(null);
			},
			["shell.minimizeHost"] = _ => { hostWindow?.Minimize(); return Task.FromResult<object>(null); },
			["shell.toggleMaximizeHost"] = _ => { hostWindow?.ToggleMaximize(); return Task.FromResult<object>(null); },
			["shell.beginDragHost"] = _ => { hostWindow?.BeginDrag(); return Task.FromResult<object>(null); },
			["shell.closeHost"] = _ => { hostWindow?.Hide(); return Task.FromResult<object>(null); },
			["config.getAutoSetWallpaperOnStart"] = _ => Wrap(config.GetAutoSetWallpaperOnStartAsync()),
			["config.setAutoSetWallpaperOnStart"] = p => config.SetAutoSetWallpaperOnStartAsync(Bool(p, "value")).ContinueWith(_ => (object)null),
			["wallpaper.getState"] = _ => Wrap(wallpaperService.GetStateAsync()),
			["wallpaper.switchType"] = p => wallpaperService.SwitchTypeAsync(EnumOf<WallpaperKind>(Str(p, "kind"))).ContinueWith(_ => (object)null),
			["wallpaper.selectCategory"] = p => wallpaperService.SelectCategoryAsync(Int32(p, "index")).ContinueWith(_ => (object)null),
			["wallpaper.search"] = p => wallpaperService.SearchAsync(Str(p, "keyword")).ContinueWith(_ => (object)null),
			["wallpaper.exitSearch"] = _ => wallpaperService.ExitSearchAsync().ContinueWith(_ => (object)null),
			["wallpaper.loadNextPage"] = _ => wallpaperService.LoadNextPageAsync().ContinueWith(_ => (object)null),
			["wallpaper.setWallpaper"] = p => Wrap(wallpaperService.SetWallpaperAsync(Str(p, "guid"), Bool(p, "clickUse"))),
			["wallpaper.stopWallpaper"] = _ => wallpaperService.StopWallpaperAsync().ContinueWith(_ => (object)null),
			["wallpaper.getPreviewMedia"] = p => Wrap(wallpaperService.GetPreviewMediaAsync(Str(p, "guid"))),
			["wallpaper.getHistoryState"] = _ => Wrap(wallpaperService.GetHistoryStateAsync()),
			["wallpaper.clearHistory"] = _ => wallpaperService.ClearHistoryAsync().ContinueWith(_ => (object)null),
			["settings.checkAutoStart"] = _ => Wrap(settingsService.CheckAutoStartAsync()),
			["settings.setAutoStart"] = p => settingsService.SetAutoStartAsync(Bool(p, "enable")).ContinueWith(_ => (object)null),
			["settings.getWallpaperCacheState"] = _ => Wrap(settingsService.GetWallpaperCacheStateAsync()),
			["settings.clearWallpaperCache"] = _ => settingsService.ClearWallpaperCacheAsync().ContinueWith(_ => (object)null),
			["settings.getWallpaperPackState"] = _ => Wrap(settingsService.GetWallpaperPackStateAsync()),
			["settings.chooseWallpaperPackPath"] = _ => Wrap(settingsService.ChooseWallpaperPackPathAsync()),
			["settings.getDynamicWallpaperSettings"] = _ => Wrap(settingsService.GetDynamicWallpaperSettingsAsync()),
			["settings.setDynamicWallpaperSettings"] = p => settingsService.SetDynamicWallpaperSettingsAsync(Dto<DynamicWallpaperSettingsDto>(p, "settings")).ContinueWith(_ => (object)null),
			["settings.getGeneralState"] = _ => Wrap(settingsService.GetGeneralStateAsync()),
			["settings.setGeneralField"] = p => settingsService.SetGeneralFieldAsync(Str(p, "field"), Value(p, "value")).ContinueWith(_ => (object)null),
		};
	}

	private static Task<object> Wrap<T>(Task<T> task) => task.ContinueWith(t => (object)t.Result);

	private static T EnumOf<T>(string value) where T : struct
	{
		if (Enum.TryParse<T>(value, ignoreCase: true, out var result))
		{
			return result;
		}
		return default;
	}

	private static string Str(JObject p, string name)
	{
		return (string)p?[name];
	}

	private static int Int32(JObject p, string name)
	{
		return p?[name]?.Value<int>() ?? 0;
	}

	private static bool Bool(JObject p, string name)
	{
		return p?[name]?.Value<bool>() ?? false;
	}

	private static object Value(JObject p, string name)
	{
		return p?[name]?.ToObject<object>();
	}

	private static T Dto<T>(JObject p, string name) where T : class
	{
		return JsonConvert.DeserializeObject<T>((p?[name]?.ToString() ?? "{}")!, JsonSettings);
	}

	private void PostError(long? id, Exception ex)
	{
		Post(new
		{
			id,
			ok = false,
			error = new
			{
				message = ex.Message,
				type = ex.GetType().Name
			}
		});
	}

	private void Post(object payload)
	{
		CoreWebView2 target = core;
		if (target == null)
		{
			return;
		}
		string json = JsonConvert.SerializeObject(payload, JsonSettings);
		dispatcher.InvokeAsync(delegate
		{
			try
			{
				target.PostWebMessageAsJson(json);
			}
			catch
			{
			}
		});
	}

	private void OnToast(object sender, PageToastEventArgs e)
	{
		Post(new
		{
			@event = "toast",
			data = e
		});
	}

	private void OnWallpaperStateChanged(object sender, EventArgs e)
	{
		Post(new
		{
			@event = "wallpaperStateChanged"
		});
	}
}
