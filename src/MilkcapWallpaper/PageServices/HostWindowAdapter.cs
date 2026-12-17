using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using MilkcapWallpaper.Bridge;
using MilkcapWallpaper.Bridge.Shell;
using MilkcapWallpaper.Views;

namespace MilkcapWallpaper.PageServices;

internal sealed class HostWindowAdapter : IHostWindow
{
	private readonly Window window;

	public HostWindowAdapter(Window window)
	{
		this.window = window;
	}

	public void Minimize()
	{
		window.WindowState = WindowState.Minimized;
	}

	public void ToggleMaximize()
	{
		window.WindowState = (window.WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
	}

	public void BeginDrag()
	{
		IntPtr handle = new WindowInteropHelper(window).Handle;
		ReleaseCapture();
		SendMessage(handle, 0xA1, (IntPtr)2, IntPtr.Zero);
	}

	public void Hide()
	{
		window.Dispatcher.BeginInvoke(new Action(() => window.Hide()), System.Windows.Threading.DispatcherPriority.Background);
	}

	public void Close()
	{
		window.Dispatcher.BeginInvoke(new Action(() => window.Close()), System.Windows.Threading.DispatcherPriority.Background);
	}

	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
