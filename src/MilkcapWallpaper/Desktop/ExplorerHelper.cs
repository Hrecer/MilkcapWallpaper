using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MilkcapWallpaper.Infrastructure.Logging;
using MilkcapWallpaper.Interop;

namespace MilkcapWallpaper.Desktop;

public static class ExplorerHelper
{
	private enum ShowWindowCommand
	{
		Hide = 0,
		Normal = 1,
		ShowMinNoActivate = 6,
		ShowMaximized = 3,
	}

	private static IShellDispatch4 shellDispatch;

	static ExplorerHelper()
	{
		LoadShellDispatch();
		AppDomain.CurrentDomain.ProcessExit += (sender, e) =>
		{
			if (shellDispatch != null)
			{
				Marshal.ReleaseComObject(shellDispatch);
			}
		};
	}

	public static void Execute(ProcessStartInfo info)
	{
		ShowWindowCommand command = ShowWindowCommand.Normal;
		switch (info.WindowStyle)
		{
		case ProcessWindowStyle.Hidden:
			command = ShowWindowCommand.Hide;
			break;
		case ProcessWindowStyle.Minimized:
			command = ShowWindowCommand.ShowMinNoActivate;
			break;
		case ProcessWindowStyle.Maximized:
			command = ShowWindowCommand.ShowMaximized;
			break;
		}
		if (shellDispatch != null)
		{
			try
			{
				shellDispatch.ShellExecute(info.FileName, info.Arguments, info.WorkingDirectory, info.Verb, (int)command);
				return;
			}
			catch (Exception ex)
			{
				AppLogger.Logger.Debug("ShellExecute failed, falling back to Process.Start: " + ex.Message, "Explorer");
			}
		}
		try
		{
			Process.Start(info);
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("Process.Start failed: " + ex.Message, "Explorer");
		}
	}

	private static void LoadShellDispatch()
	{
		IShellWindows shellWindows = null;
		MilkcapWallpaper.Interop.IServiceProvider serviceProvider = null;
		IShellBrowser shellBrowser = null;
		IShellView shellView = null;
		IShellFolderViewDual folderView = null;
		try
		{
			Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
			shellWindows = (IShellWindows)new ShellWindows();
			serviceProvider = (MilkcapWallpaper.Interop.IServiceProvider)shellWindows.FindWindowSW(0, null, 8, out _, 1);
			shellBrowser = (IShellBrowser)serviceProvider.QueryService(sid, typeof(IShellBrowser).GUID);
			shellBrowser.QueryActiveShellView(out shellView);
			shellView.GetItemObject(0u, typeof(IDispatch).GUID, out IntPtr item);
			folderView = (IShellFolderViewDual)Marshal.GetObjectForIUnknown(item);
			shellDispatch = (IShellDispatch4)folderView.Application;
		}
		catch (Exception ex)
		{
			AppLogger.Logger.Debug("LoadShellDispatch failed: " + ex.Message, "Explorer");
		}
		finally
		{
			Release(shellWindows);
			Release(serviceProvider);
			Release(shellBrowser);
			Release(shellView);
			Release(folderView);
		}
	}

	private static void Release(object value)
	{
		if (value != null)
		{
			Marshal.ReleaseComObject(value);
		}
	}
}
