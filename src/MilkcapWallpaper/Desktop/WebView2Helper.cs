using Microsoft.Web.WebView2.Core;

namespace MilkcapWallpaper.Desktop;

public static class WebView2Helper
{
	public static bool IsRuntimeInstalled()
	{
		try
		{
			return !string.IsNullOrEmpty(CoreWebView2Environment.GetAvailableBrowserVersionString(null));
		}
		catch (WebView2RuntimeNotFoundException)
		{
			return false;
		}
	}
}
