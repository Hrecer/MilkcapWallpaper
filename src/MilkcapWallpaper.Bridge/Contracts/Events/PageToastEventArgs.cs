using System;
using MilkcapWallpaper.Bridge.Enums;

namespace MilkcapWallpaper.Bridge.Events;

public sealed class PageToastEventArgs : EventArgs
{
	public string Message { get; set; }

	public double DurationSeconds { get; set; }

	public ToastKind Kind { get; set; }
}
