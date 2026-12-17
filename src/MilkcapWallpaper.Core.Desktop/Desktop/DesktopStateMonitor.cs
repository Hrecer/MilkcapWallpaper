using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MilkcapWallpaper.Core.Desktop.Interop;

namespace MilkcapWallpaper.Core.Desktop;

public sealed class DesktopStateMonitor : IDisposable
{
	private sealed class MessageWindow : NativeWindow
	{
		private readonly DesktopStateMonitor owner;

		public MessageWindow(DesktopStateMonitor owner)
		{
			this.owner = owner;
		}

		protected override void WndProc(ref Message m)
		{
			base.WndProc(ref m);
			if (m.Msg == owner.taskbarCreatedMessage)
			{
				IntPtr current = User32.GetShellWindow();
				if (current != owner.shellWindowHandle)
				{
					owner.shellWindowHandle = current;
					owner.ExplorerRestarted?.Invoke(owner, EventArgs.Empty);
				}
			}
			else if (m.Msg == owner.fullScreenToggledMessage && m.WParam.ToInt32() == 2)
			{
				owner.WindowFullScreenToggled?.Invoke(owner, m.LParam.ToInt32() == 1);
			}
		}
	}

	private readonly uint taskbarCreatedMessage;

	private readonly uint fullScreenToggledMessage;

	private readonly MessageWindow messageWindow;

	private IntPtr shellWindowHandle;

	private APPBARDATA appBarData;

	private bool disposed;

	public event EventHandler ExplorerRestarted;

	public event EventHandler<bool> WindowFullScreenToggled;

	public DesktopStateMonitor()
	{
		taskbarCreatedMessage = User32.RegisterWindowMessage("TaskbarCreated");
		fullScreenToggledMessage = User32.RegisterWindowMessage("FullScreenToggled");
		shellWindowHandle = User32.GetShellWindow();
		messageWindow = new MessageWindow(this);
		messageWindow.CreateHandle(new CreateParams());
		appBarData = new APPBARDATA
		{
			hWnd = messageWindow.Handle,
			uCallbackMessage = fullScreenToggledMessage,
		};
		appBarData.cbSize = Marshal.SizeOf(appBarData);
		Shell32.SHAppBarMessage(ABM.NEW, ref appBarData);
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		Shell32.SHAppBarMessage(ABM.REMOVE, ref appBarData);
		messageWindow.DestroyHandle();
	}
}
