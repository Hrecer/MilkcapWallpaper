using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using MilkcapWallpaper.Core.Desktop.Interop;

namespace MilkcapWallpaper.Core.Desktop;

public static class WindowHelper
{
	private static class DiagNative
	{
		public delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

		public struct Rect
		{
			public int Left;

			public int Top;

			public int Right;

			public int Bottom;
		}

		[DllImport("user32.dll")]
		public static extern bool EnumWindows(EnumProc callback, IntPtr lParam);

		[DllImport("user32.dll")]
		public static extern bool IsWindow(IntPtr hwnd);

		[DllImport("user32.dll")]
		public static extern bool IsWindowVisible(IntPtr hwnd);

		[DllImport("user32.dll")]
		public static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

		[DllImport("user32.dll")]
		public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

		[DllImport("user32.dll")]
		public static extern IntPtr GetShellWindow();

		[DllImport("user32.dll")]
		public static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll")]
		public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string windowName);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern int GetClassName(IntPtr hwnd, StringBuilder className, int maxCount);

		[DllImport("user32.dll")]
		public static extern bool RedrawWindow(IntPtr hwnd, IntPtr updateRect, IntPtr updateRegion, uint flags);

		[DllImport("user32.dll")]
		public static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);

		[DllImport("user32.dll")]
		public static extern bool InvalidateRect(IntPtr hwnd, IntPtr rect, bool erase);

		[DllImport("user32.dll")]
		public static extern bool UpdateWindow(IntPtr hwnd);
	}

	private static readonly int CurrentProcessId = Process.GetCurrentProcess().Id;

	public static bool IsWindowExists(Window window)
	{
		if (window == null)
		{
			return false;
		}
		IntPtr handle = new WindowInteropHelper(window).Handle;
		if (handle == IntPtr.Zero)
		{
			return false;
		}
		return User32.IsWindow(handle);
	}

	public static bool IsAnyWindowMaximized()
	{
		IntPtr desktopWindow = User32.GetDesktopWindow();
		if (desktopWindow == IntPtr.Zero)
		{
			return false;
		}
		IntPtr foregroundWindow = User32.GetForegroundWindow();
		if (foregroundWindow != desktopWindow && User32.IsZoomed(foregroundWindow))
		{
			return true;
		}
		IntPtr child = IntPtr.Zero;
		while (true)
		{
			child = User32.FindWindowEx(desktopWindow, child, null, null);
			if (child == IntPtr.Zero)
			{
				return false;
			}
			if (User32.IsZoomed(child) && User32.IsWindowVisible(child))
			{
				break;
			}
			
		}
		return true;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

	private static bool IsDesktopWindow(IntPtr hwnd)
	{
		StringBuilder className = new StringBuilder(32);
		if (GetClassName(hwnd, className, className.Capacity) == 0)
		{
			return false;
		}
		string name = className.ToString();
		return name == "Progman" || name == "WorkerW";
	}

	public static string DescribeWindow(IntPtr hwnd)
	{
		try
		{
			if (hwnd == IntPtr.Zero)
			{
				return "0x0";
			}
			if (!DiagNative.IsWindow(hwnd))
			{
				return $"0x{hwnd.ToInt64():X}(destroyed)";
			}
			DiagNative.GetWindowThreadProcessId(hwnd, out var processId);
			DiagNative.GetWindowRect(hwnd, out var rect);
			IntPtr ancestor = DiagNative.GetAncestor(hwnd, 1u);
			string text = ((processId == CurrentProcessId) ? "OWN" : "other");
			return $"0x{hwnd.ToInt64():X}[{DiagClassName(hwnd)}] pid={processId}({text}) vis={DiagNative.IsWindowVisible(hwnd)} " + $"parent=0x{ancestor.ToInt64():X}[{DiagClassName(ancestor)}] rect=({rect.Left},{rect.Top},{rect.Right},{rect.Bottom})";
		}
		catch (Exception ex)
		{
			return $"0x{hwnd.ToInt64():X}(describe failed: {ex.Message})";
		}
	}

	public static void RefreshDesktopAfterWallpaperOverlayClose()
	{
		const uint flags = 0x0001u | 0x0004u | 0x0080u | 0x0100u | 0x0200u;
		try
		{
			IntPtr progman = DiagNative.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null);
			RedrawDesktopWindow(progman, flags);
			IntPtr shellWindow = DiagNative.GetShellWindow();
			if (shellWindow != progman)
			{
				RedrawDesktopWindow(shellWindow, flags);
			}
			DiagNative.EnumWindows((hwnd, _) =>
			{
				string className = DiagClassName(hwnd);
				if ((className != "Progman" && className != "WorkerW") || !DiagNative.IsWindowVisible(hwnd))
				{
					return true;
				}
				IntPtr defView = DiagNative.FindWindowEx(hwnd, IntPtr.Zero, "SHELLDLL_DefView", null);
				if (className == "WorkerW" && defView == IntPtr.Zero)
				{
					try
					{
						DiagNative.ShowWindow(hwnd, 0);
					}
					finally
					{
						DiagNative.ShowWindow(hwnd, 5);
					}
				}
				RedrawDesktopWindow(hwnd, flags);
				if (defView != IntPtr.Zero)
				{
					RedrawDesktopWindow(defView, flags);
					IntPtr listView = DiagNative.FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
					if (listView != IntPtr.Zero)
					{
						RedrawDesktopWindow(listView, flags);
					}
				}
				return true;
			}, IntPtr.Zero);
			Logger.Debug("RefreshDesktopAfterWallpaperOverlayClose completed.", "Wallpaper");
		}
		catch (Exception ex)
		{
			Logger.Debug("Refresh desktop after wallpaper overlay close failed: " + ex.Message, "Wallpaper");
		}
	}

	private static void RedrawDesktopWindow(IntPtr hwnd, uint flags)
	{
		if (hwnd == IntPtr.Zero || !DiagNative.IsWindow(hwnd))
		{
			return;
		}
		DiagNative.InvalidateRect(hwnd, IntPtr.Zero, true);
		DiagNative.UpdateWindow(hwnd);
		DiagNative.RedrawWindow(hwnd, IntPtr.Zero, IntPtr.Zero, flags);
	}

	private static string DiagClassName(IntPtr hwnd)
	{
		if (hwnd == IntPtr.Zero)
		{
			return "";
		}
		StringBuilder buffer = new StringBuilder(256);
		return (DiagNative.GetClassName(hwnd, buffer, buffer.Capacity) > 0) ? buffer.ToString() : "";
	}

	public static bool IsForegroundWindowFullScreen()
	{
		try
		{
			IntPtr foregroundWindow = User32.GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero || foregroundWindow == User32.GetDesktopWindow() || foregroundWindow == User32.GetShellWindow() || !User32.IsWindowVisible(foregroundWindow) || User32.IsIconic(foregroundWindow))
			{
				return false;
			}
			if (IsDesktopWindow(foregroundWindow))
			{
				return false;
			}
			User32.GetWindowThreadProcessId(foregroundWindow, out var processId);
			if (processId == CurrentProcessId)
			{
				return false;
			}
			if (!User32.GetWindowRect(foregroundWindow, out var lpRect))
			{
				return false;
			}
			Rectangle bounds = Screen.FromHandle(foregroundWindow).Bounds;
			return Math.Abs(lpRect.left - bounds.Left) <= 2 && Math.Abs(lpRect.top - bounds.Top) <= 2 && Math.Abs(lpRect.right - bounds.Right) <= 2 && Math.Abs(lpRect.bottom - bounds.Bottom) <= 2;
		}
		catch
		{
			return false;
		}
	}

	public static void SetAltTabVisible(Window window, bool visible)
	{
		WindowInteropHelper helper = new WindowInteropHelper(window);
		if (helper.Handle != IntPtr.Zero)
		{
			SetVisible();
			return;
		}
		window.SourceInitialized += (object _, EventArgs _) =>
		{
			SetVisible();
		};
		void SetVisible()
		{
			uint exStyle = (uint)User32.GetWindowLong(helper.Handle, GWL.EXSTYLE);
			IntPtr newValue = (IntPtr)(uint)((!visible) ? ((int)(exStyle | 0x80)) : ((int)exStyle & -129));
			User32.SetWindowLong(helper.Handle, GWL.EXSTYLE, newValue);
		}
	}

	public static void SetNoActivate(Window window)
	{
		WindowInteropHelper helper = new WindowInteropHelper(window);
		if (helper.Handle != IntPtr.Zero)
		{
			ApplyNoActivate();
			return;
		}
		window.SourceInitialized += (object _, EventArgs _) =>
		{
			ApplyNoActivate();
		};
		void ApplyNoActivate()
		{
			uint windowLong = (uint)User32.GetWindowLong(helper.Handle, GWL.EXSTYLE);
			windowLong |= 0x8000000;
			User32.SetWindowLong(helper.Handle, GWL.EXSTYLE, (IntPtr)windowLong);
		}
	}

	public static System.Windows.Rect DeviceRectToDip(Window window, Rectangle rect)
	{
		Matrix matrix = PresentationSource.FromVisual(window)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
		System.Windows.Point topLeft = matrix.Transform(new System.Windows.Point(rect.Left, rect.Top));
		System.Windows.Point bottomRight = matrix.Transform(new System.Windows.Point(rect.Right, rect.Bottom));
		return new System.Windows.Rect(topLeft, bottomRight);
	}

}
