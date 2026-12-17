using System;

namespace MilkcapWallpaper.Core.Abstractions.Events;

public sealed class WallpaperFailedEventArgs : EventArgs
{
	public string Message { get; set; }
}
