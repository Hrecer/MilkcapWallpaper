using System;
using MilkcapWallpaper.Bridge.Events;

namespace MilkcapWallpaper.Bridge;

public sealed class PageEventSink
{
	public event EventHandler<PageToastEventArgs> Toast;

	public event EventHandler WallpaperStateChanged;

	public void RaiseToast(PageToastEventArgs args)
	{
		Toast?.Invoke(this, args);
	}

	public void RaiseWallpaperStateChanged()
	{
		WallpaperStateChanged?.Invoke(this, EventArgs.Empty);
	}
}
