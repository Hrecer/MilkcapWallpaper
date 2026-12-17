using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Infrastructure.Logging;

namespace MilkcapWallpaper.Tray;

internal sealed class TrayMenuState
{
	public bool IsShowing { get; set; }

	public bool IsPlaying { get; set; }

	public WallpaperKind? ActiveKind { get; set; }

	public bool HasLastUsed { get; set; }
}

internal sealed class TrayIconManager
{
	private System.Windows.Forms.NotifyIcon notifyIcon;

	private Icon icon;

	private ContextMenuStrip contextMenu;

	private ToolStripMenuItem playItem;

	private ToolStripMenuItem pauseItem;

	private ToolStripMenuItem stopItem;

	private ToolStripMenuItem enableItem;

	private ToolStripSeparator exitSeparator;

	private readonly Func<bool> isExiting;

	private readonly Action showPageHostWindow;

	private readonly Action openSettingsPage;

	private readonly Action stopWallpaper;

	private readonly Func<Task> applyLastUsedWallpaper;

	private readonly Action exitApplication;

	private Func<TrayMenuState> stateProvider;

	public TrayIconManager(Func<bool> isExiting, Action showPageHostWindow, Action openSettingsPage, Action stopWallpaper, Func<Task> applyLastUsedWallpaper, Action exitApplication)
	{
		this.isExiting = isExiting;
		this.showPageHostWindow = showPageHostWindow;
		this.openSettingsPage = openSettingsPage;
		this.stopWallpaper = stopWallpaper;
		this.applyLastUsedWallpaper = applyLastUsedWallpaper;
		this.exitApplication = exitApplication;
	}

	public void Show(string productName, Func<TrayMenuState> stateProvider, Action<string> onPlay, Action<string> onPause)
	{
		this.stateProvider = stateProvider;
		contextMenu = new ContextMenuStrip
		{
			ShowImageMargin = false,
		};
		ToolStripMenuItem openItem = new ToolStripMenuItem("打开设置页面");
		ToolStripSeparator openSeparator = new ToolStripSeparator();
		playItem = new ToolStripMenuItem("播放动态壁纸");
		pauseItem = new ToolStripMenuItem("暂停动态壁纸");
		stopItem = new ToolStripMenuItem("停用桌面壁纸");
		enableItem = new ToolStripMenuItem("启用桌面壁纸");
		exitSeparator = new ToolStripSeparator();
		ToolStripMenuItem exitItem = new ToolStripMenuItem("退出奶盖壁纸");
		contextMenu.Items.AddRange(new ToolStripItem[8]
		{
			openItem, openSeparator, playItem, pauseItem, stopItem, enableItem, exitSeparator, exitItem,
		});
		contextMenu.Opening += (sender, e) => UpdateMenuState();
		contextMenu.Opened += (sender, e) => RepositionContextMenu();
		openItem.Click += (sender, e) => openSettingsPage();
		playItem.Click += (sender, e) => onPlay(productName);
		pauseItem.Click += (sender, e) => onPause(productName);
		stopItem.Click += (sender, e) => stopWallpaper();
		enableItem.Click += async (sender, e) =>
		{
			try
			{
				await applyLastUsedWallpaper();
			}
			catch (Exception ex)
			{
				AppLogger.Logger.Debug("Tray enable wallpaper failed: " + ex, "Tray");
			}
		};
		exitItem.Click += (sender, e) =>
		{
			if (!isExiting())
			{
				exitApplication();
			}
		};

		icon = Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath);
		notifyIcon = new System.Windows.Forms.NotifyIcon
		{
			Text = productName,
			Icon = icon,
			ContextMenuStrip = contextMenu,
			Visible = true,
		};
		notifyIcon.MouseClick += (sender, e) =>
		{
			if (e.Button == MouseButtons.Left)
			{
				showPageHostWindow();
			}
		};
	}

	public void ShowError(string title, string message)
	{
		if (notifyIcon == null)
		{
			return;
		}
		notifyIcon.BalloonTipTitle = title;
		notifyIcon.BalloonTipText = message;
		notifyIcon.BalloonTipIcon = ToolTipIcon.Warning;
		notifyIcon.ShowBalloonTip(3000);
	}

	private void RepositionContextMenu()
	{
		if (contextMenu == null || !contextMenu.Visible)
		{
			return;
		}
		contextMenu.PerformLayout();
		Point cursor = Cursor.Position;
		Rectangle area = Screen.FromPoint(cursor).WorkingArea;
		int width = contextMenu.Width;
		int height = contextMenu.Height;
		int x = cursor.X - width;
		int y = cursor.Y - height - 4;
		x = Math.Max(area.Left, Math.Min(x, Math.Max(area.Left, area.Right - width)));
		y = Math.Max(area.Top, Math.Min(y, Math.Max(area.Top, area.Bottom - height)));
		contextMenu.Location = new Point(x, y);
	}

	private void UpdateMenuState()
	{
		TrayMenuState state = stateProvider?.Invoke() ?? new TrayMenuState();
		bool isDynamic = state.IsShowing && state.ActiveKind == WallpaperKind.Dynamic;
		bool showPlay = isDynamic && !state.IsPlaying;
		bool showPause = isDynamic && state.IsPlaying;
		bool showStop = state.IsShowing;
		bool showEnable = !state.IsShowing && state.HasLastUsed;
		playItem.Visible = showPlay;
		pauseItem.Visible = showPause;
		stopItem.Visible = showStop;
		enableItem.Visible = showEnable;
		exitSeparator.Visible = showPlay || showPause || showStop || showEnable;
	}

	public void Dispose()
	{
		if (notifyIcon != null)
		{
			notifyIcon.Visible = false;
			notifyIcon.Dispose();
			notifyIcon = null;
		}
		if (contextMenu != null)
		{
			contextMenu.Dispose();
			contextMenu = null;
		}
		if (icon != null)
		{
			icon.Dispose();
			icon = null;
		}
	}
}
