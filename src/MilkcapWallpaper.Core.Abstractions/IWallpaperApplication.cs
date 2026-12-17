using System;
using System.Threading.Tasks;
using MilkcapWallpaper.Core.Abstractions.Events;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Core.Abstractions.Models;

namespace MilkcapWallpaper.Core.Abstractions;

public interface IWallpaperApplication : IDisposable
{
	bool IsShowing { get; }

	WallpaperStatus GetStatus();

	Task<WallpaperApplyResult> ApplyAsync(WallpaperApplyRequest request);

	void Stop(WallpaperStopOptions options);

	void Play();

	void Pause(WallpaperPauseKind kind);

	void UpdateRuntimeSettings(WallpaperRuntimeSettings settings);

	void RefreshAfterDisplaySettingsChanged();

	void RefreshAfterExplorerRestarted();

	event EventHandler<WallpaperFailedEventArgs> Failed;

	event EventHandler<bool> ManualPauseChanged;
}
