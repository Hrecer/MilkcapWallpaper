using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using LibVLCSharp.WPF;
using MilkcapWallpaper.Core.Abstractions;
using MilkcapWallpaper.Core.Abstractions.Enums;
using MilkcapWallpaper.Core.Abstractions.Models;
using MilkcapWallpaper.Core.Desktop.Interop;
using MediaPlayer = LibVLCSharp.Shared.MediaPlayer;
using VlcMedia = LibVLCSharp.Shared.Media;

namespace MilkcapWallpaper.Core.Desktop.Media;

public partial class WallpaperWindow : Window, INotifyPropertyChanged
{
	private struct NativeRect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;

		public override string ToString()
		{
			return $"{Left},{Top},{Right - Left},{Bottom - Top}";
		}
	}

	private static readonly IntPtr HwndBottom = new IntPtr(1);

	private LibVLC _libVlc;

	private VlcMedia _currentMedia;

	private string _currentWallpaperPath;

	private bool _playbackRequested;

	private bool _resourcesDisposed;

	private bool usesHardwareDecoding;

	private bool _desktopLayerInitialized;

	private MediaPlayer _mediaPlayer;

	public bool IsPlaying { get; set; }

	public MediaPlayer MediaPlayer
	{
		get
		{
			return _mediaPlayer;
		}
		set
		{
			SetField(ref _mediaPlayer, value);
		}
	}

	public Screen Screen { get; set; }

	public WallpaperKind Kind { get; set; }

	public string MediaPath { get; set; }

	public WallpaperRuntimeSettings Settings { get; set; } = new WallpaperRuntimeSettings();

	public event EventHandler<bool> ManualPauseChanged;

	public event PropertyChangedEventHandler PropertyChanged;

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool GetClientRect(IntPtr hWnd, out NativeRect rect);

	public WallpaperWindow()
	{
		InitializeComponent();
		try
		{
			WindowHelper.SetNoActivate(this);
		}
		catch (Exception ex)
		{
			Logger.Debug("Initialize wallpaper window style failed: " + ex.Message, "DynamicWallpaper");
		}
		finally
		{
			Loaded += WallpaperWindow_Loaded;
			Unloaded += WallpaperWindow_Unloaded;
			Closing += WallpaperWindow_Closing;
		}
	}

	public void ResolutionAware()
	{
		try
		{
			if (Screen == null)
			{
				return;
			}
			IntPtr handle = new WindowInteropHelper(this).Handle;
			if (handle != IntPtr.Zero)
			{
				WindowState = WindowState.Normal;
				RECT rect = new RECT
				{
					left = Screen.Bounds.Left,
					top = Screen.Bounds.Top,
					right = Screen.Bounds.Right,
					bottom = Screen.Bounds.Bottom
				};
				IntPtr ancestor = User32.GetAncestor(handle, 1u);
				int mapOffset = 0;
				if (ancestor != IntPtr.Zero)
				{
					mapOffset = User32.MapWindowPoints(IntPtr.Zero, ancestor, ref rect, 2);
				}
				else
				{
					Rectangle virtualScreen = SystemInformation.VirtualScreen;
					rect.left -= virtualScreen.Left;
					rect.right -= virtualScreen.Left;
					rect.top -= virtualScreen.Top;
					rect.bottom -= virtualScreen.Top;
				}
				bool positioned = User32.SetWindowPos(handle, HwndBottom, rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top, SWP.NOACTIVATE | SWP.NOOWNERZORDER);
				bool windowRect = GetWindowRect(handle, out var actualRect);
				NativeRect parentRect = default;
				NativeRect parentClientRect = default;
				bool hasParentRect = ancestor != IntPtr.Zero && GetWindowRect(ancestor, out parentRect);
				bool hasParentClient = ancestor != IntPtr.Zero && GetClientRect(ancestor, out parentClientRect);
				Logger.Debug(string.Format("Wallpaper position: screen={0}, bounds={1}, parent={2}, mapOffset={3}, target={4},{5},{6},{7}, setWindowPos={8}, windowRect={9}, parentRect={10}, parentClient={11}, windowState={12}, actual={13}x{14}.", Screen.DeviceName, Screen.Bounds, ancestor, mapOffset, rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top, positioned, windowRect ? actualRect.ToString() : "unavailable", hasParentRect ? parentRect.ToString() : "unavailable", hasParentClient ? parentClientRect.ToString() : "unavailable", WindowState, ActualWidth, ActualHeight), "WallpaperDiagnostic");
			}
		}
		catch (Exception ex)
		{
			Logger.Debug("Resize wallpaper window failed: " + ex.Message, "DynamicWallpaper");
		}
	}

	private void RevealWallpaper()
	{
		SetWallpaperVisible(visible: true);
	}

	private void SetWallpaperVisible(bool visible)
	{
		if (!Dispatcher.CheckAccess())
		{
			Dispatcher.BeginInvoke(new Action(() => SetWallpaperVisible(visible)), DispatcherPriority.Render);
			return;
		}
		Opacity = visible ? 1 : 0;
	}

	private void WallpaperWindow_Unloaded(object sender, RoutedEventArgs e)
	{
		DisposeWallpaperResources();
	}

	private void WallpaperWindow_Closing(object sender, CancelEventArgs e)
	{
		if (!e.Cancel)
		{
			DisposeWallpaperResources();
		}
	}

	private void WallpaperWindow_Loaded(object sender, RoutedEventArgs e)
	{
		if (Screen == null)
		{
			Screen = Screen.PrimaryScreen;
		}
		EnsureDesktopLayerInitialized();
		ResolutionAware();
		QueueResolutionAware();
	}

	public bool RefreshScreen(Screen screen, bool forceDesktopLayer = false)
	{
		if (screen != null)
		{
			Screen = screen;
		}
		else if (Screen == null)
		{
			Screen = Screen.PrimaryScreen;
		}
		if (Kind == WallpaperKind.Static)
		{
			return true;
		}
		bool flag = EnsureDesktopLayerInitialized(forceDesktopLayer);
		if (!flag && IsVisible)
		{
			Hide();
		}
		if (!flag)
		{
			return false;
		}
		ResolutionAware();
		QueueResolutionAware();
		return flag;
	}

	public bool ShowWallpaper()
	{
		if (_resourcesDisposed)
		{
			return false;
		}
		string path = MediaPath;
		if (!File.Exists(path))
		{
			return false;
		}
		SetWallpaperVisible(visible: false);
		if (Kind == WallpaperKind.Static)
		{
			return ShowStaticWallpaper(path);
		}
		if (!RefreshScreen(Screen, forceDesktopLayer: true))
		{
			if (IsVisible)
			{
				Hide();
			}
			return false;
		}
		if (!IsVisible)
		{
			Show();
			if (!RefreshScreen(Screen, forceDesktopLayer: true))
			{
				return false;
			}
		}
		return ShowDynamicWallpaper(path);
	}

	private bool ShowStaticWallpaper(string path)
	{
		Logger.Debug($"Static wallpaper request: screen={Screen?.DeviceName}, path={path}, exists={File.Exists(path)}.", "WallpaperDiagnostic");
		ReleaseCurrentMedia(stopPlayer: true);
		_playbackRequested = false;
		IsPlaying = false;
		videoView.Visibility = Visibility.Collapsed;
		if (ShowStaticWallpaperInDesktopLayer(path))
		{
			return true;
		}
		Logger.Debug("Static wallpaper desktop overlay failed; system wallpaper left unchanged: " + path, "Wallpaper");
		return false;
	}

	private bool ShowStaticWallpaperInDesktopLayer(string path)
	{
		BitmapImage bitmapImage;
		try
		{
			bitmapImage = LoadBitmapImage(path);
		}
		catch (Exception ex)
		{
			Logger.Debug("Load static wallpaper image failed: " + ex.Message, "Wallpaper");
			return false;
		}
		if (!EnsureDesktopLayerInitialized(force: true))
		{
			Logger.Debug("Static wallpaper overlay could not initialize the desktop layer.", "Wallpaper");
			return false;
		}
		if (!IsVisible)
		{
			Show();
			if (!EnsureDesktopLayerInitialized(force: true))
			{
				Hide();
				Logger.Debug("Static wallpaper overlay lost the desktop layer after showing the window.", "Wallpaper");
				return false;
			}
		}
		ResolutionAware();
		QueueResolutionAware();
		try
		{
			staticImage.Source = bitmapImage;
			staticImage.Visibility = Visibility.Visible;
			_currentWallpaperPath = path;
			RevealWallpaper();
			Logger.Debug($"Static overlay visible: image={bitmapImage.PixelWidth}x{bitmapImage.PixelHeight}, screen={Screen?.DeviceName}, actualWindow={ActualWidth}x{ActualHeight}.", "WallpaperDiagnostic");
			return true;
		}
		catch (Exception ex)
		{
			Logger.Debug("Show static wallpaper overlay failed: " + ex.Message, "Wallpaper");
			SetWallpaperVisible(visible: false);
			return false;
		}
	}

	private void QueueResolutionAware()
	{
		if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
		{
			Dispatcher.BeginInvoke(new Action(ResolutionAware), DispatcherPriority.ContextIdle);
		}
	}

	private bool EnsureVlcInitialized()
	{
		if (_libVlc != null && _mediaPlayer != null)
		{
			return true;
		}
		try
		{
			if (!VlcRuntime.TryInitialize(out var errorMessage))
			{
				Logger.Debug("Initialize VLC wallpaper view failed: " + errorMessage, "DynamicWallpaper");
				return false;
			}
			string[] options = Settings.Loop
				? new[] { "--input-repeat=100000", "--no-audio" }
				: new[] { "--no-audio" };
			_libVlc = VlcRuntime.CreateWallpaperLibVlc(Settings.KeepScreenOn, options);
			usesHardwareDecoding = VlcRuntime.IsHardwareDecodingEnabled;
			MediaPlayer = new MediaPlayer(_libVlc)
			{
				Fullscreen = false,
				Scale = 0f,
				Mute = Settings.Mute,
				Volume = 0,
			};
			MediaPlayer.EncounteredError += MediaPlayer_EncounteredError;
			return true;
		}
		catch (Exception ex)
		{
			Logger.Debug("Initialize VLC wallpaper view failed: " + ex.Message, "DynamicWallpaper");
			return false;
		}
	}

	private bool EnsureVideoOutputInitialized()
	{
		videoView.ApplyTemplate();
		videoView.UpdateLayout();
		videoView.SetCurrentValue(VideoView.MediaPlayerProperty, _mediaPlayer);
		if (_mediaPlayer.Hwnd != IntPtr.Zero && User32.IsWindow(_mediaPlayer.Hwnd))
		{
			ResizeNativeVideoOutputToScreen();
			return true;
		}
		Logger.Debug("Wallpaper video output HWND is not ready; playback skipped.", "DynamicWallpaper");
		return false;
	}

	private bool ShowDynamicWallpaper(string path)
	{
		string fallbackPath = path;
		try
		{
			if (!EnsureVlcInitialized())
			{
				SetWallpaperVisible(visible: false);
				if (IsVisible)
				{
					Hide();
				}
				return false;
			}
			staticImage.Source = null;
			staticImage.Visibility = Visibility.Collapsed;
			videoView.Visibility = Visibility.Visible;
			ReleaseCurrentMedia(stopPlayer: true);
			if (!EnsureVideoOutputInitialized())
			{
				IsPlaying = false;
				SetWallpaperVisible(visible: false);
				if (IsVisible)
				{
					Hide();
				}
				return false;
			}
			_playbackRequested = true;
			VlcMedia media = (_currentMedia = new VlcMedia(_libVlc, new Uri(path)));
			_currentWallpaperPath = path;
			media.ParsedChanged += Media_ParsedChanged;
			if (!_mediaPlayer.Play(media))
			{
				Logger.Debug("VLC MediaPlayer.Play returned false: " + path, "DynamicWallpaper");
				ReleaseCurrentMedia(stopPlayer: true);
				IsPlaying = false;
				if (TryFallbackFromHardwareDecoding(fallbackPath))
				{
					return true;
				}
				SetWallpaperVisible(visible: false);
				return false;
			}
			IsPlaying = true;
			ResizeNativeVideoOutputToScreen();
			Dispatcher.BeginInvoke(new Action(ResizeNativeVideoOutputToScreen), DispatcherPriority.Render);
			ScheduleVideoLayoutRefresh();
			media.Parse();
			return true;
		}
		catch (Exception ex)
		{
			Logger.Debug("Show dynamic wallpaper failed: " + ex.Message, "DynamicWallpaper");
			ReleaseCurrentMedia(stopPlayer: true);
			IsPlaying = false;
			_playbackRequested = false;
			if (TryFallbackFromHardwareDecoding(fallbackPath))
			{
				return true;
			}
			SetWallpaperVisible(visible: false);
			if (IsVisible)
			{
				Hide();
			}
			return false;
		}
	}

	private bool TryFallbackFromHardwareDecoding(string path)
	{
		if (!usesHardwareDecoding || string.IsNullOrEmpty(path) || !File.Exists(path))
		{
			return false;
		}
		if (VlcRuntime.IsHardwareDecodingEnabled && !VlcRuntime.TryFallbackToSoftwareDecoding())
		{
			return false;
		}
		Logger.Debug("Retrying dynamic wallpaper with software decoding: " + path, "DynamicWallpaper");
		try
		{
			ReleaseCurrentMedia(stopPlayer: true);
			MediaPlayer?.Dispose();
			MediaPlayer = null;
			_libVlc?.Dispose();
			_libVlc = null;
			usesHardwareDecoding = false;
			return ShowDynamicWallpaper(path);
		}
		catch (Exception ex)
		{
			Logger.Debug("Software decoding fallback failed: " + ex.Message, "DynamicWallpaper");
			return false;
		}
	}

	private void MediaPlayer_EncounteredError(object sender, EventArgs e)
	{
		if (!_playbackRequested || _resourcesDisposed)
		{
			return;
		}
		string path = _currentWallpaperPath;
		if (string.IsNullOrEmpty(path))
		{
			return;
		}
		if (Dispatcher.CheckAccess())
		{
			TryFallbackFromHardwareDecoding(path);
			return;
		}
		Dispatcher.BeginInvoke((Action)(() => TryFallbackFromHardwareDecoding(path)), DispatcherPriority.Background);
	}

	public bool IsShowingWallpaperPath(string path)
	{
		return !_resourcesDisposed && !string.IsNullOrWhiteSpace(path) && string.Equals(_currentWallpaperPath, path, StringComparison.OrdinalIgnoreCase);
	}

	private static BitmapImage LoadBitmapImage(string path)
	{
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		bitmapImage.UriSource = new Uri(path);
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return bitmapImage;
	}

	private async void ScheduleVideoLayoutRefresh()
	{
		VlcMedia media = _currentMedia;
		for (int attempt = 1; attempt <= 15; attempt++)
		{
			await Task.Delay(200);
			if (_resourcesDisposed || !IsVisible || !_playbackRequested || _mediaPlayer == null || media != _currentMedia)
			{
				return;
			}
			try
			{
				uint videoWidth = 0u;
				uint videoHeight = 0u;
				_mediaPlayer.Size(0u, ref videoWidth, ref videoHeight);
				if (videoWidth == 0 || videoHeight == 0)
				{
					continue;
				}
				UpdateVideoViewSize(videoWidth, videoHeight);
				RevealWallpaper();
				Logger.Debug($"Video layout resolved after playback: attempt={attempt}, source={videoWidth}x{videoHeight}.", "WallpaperDiagnostic");
				return;
			}
			catch (Exception ex)
			{
				Logger.Debug("Read video size after playback failed: " + ex.Message, "DynamicWallpaper");
				return;
			}
		}
		Logger.Debug("Video layout remained unresolved after playback.", "WallpaperDiagnostic");
		if (_playbackRequested)
		{
			TryFallbackFromHardwareDecoding(_currentWallpaperPath);
		}
	}

	private void Media_ParsedChanged(object sender, MediaParsedChangedEventArgs e)
	{
		if (e.ParsedStatus != MediaParsedStatus.Done || sender != _currentMedia || _resourcesDisposed || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
		{
			return;
		}
		Dispatcher.BeginInvoke((Action)(() =>
		{
			try
			{
				if (sender == _currentMedia && !_resourcesDisposed && _playbackRequested && IsVisible && _mediaPlayer != null)
				{
					RefreshVideoLayout();
				}
			}
			catch (Exception ex)
			{
				Logger.Debug("Refresh video layout after parse failed: " + ex.Message, "DynamicWallpaper");
			}
		}), DispatcherPriority.Background);
	}

	public void RefreshVideoLayout()
	{
		if (!Dispatcher.CheckAccess())
		{
			Dispatcher.BeginInvoke(new Action(RefreshVideoLayout), DispatcherPriority.Background);
		}
		else if (!_resourcesDisposed && IsVisible && _mediaPlayer != null)
		{
			uint px = 0u;
			uint py = 0u;
			try
			{
				_mediaPlayer.Size(0u, ref px, ref py);
				UpdateVideoViewSize(px, py);
			}
			catch (Exception ex)
			{
				Logger.Debug("Read VLC video size failed: " + ex.Message, "DynamicWallpaper");
			}
		}
	}

	private void UpdateVideoViewSize(uint videoWidth, uint videoHeight)
	{
		if (videoWidth != 0 && videoHeight != 0)
		{
			System.Windows.Rect screenRect = WindowHelper.DeviceRectToDip(this, Screen?.Bounds ?? SystemInformation.VirtualScreen);
			double screenWidth = Math.Max(1.0, screenRect.Width);
			double screenHeight = Math.Max(1.0, screenRect.Height);
			double screenRatio = screenWidth / screenHeight;
			double videoRatio = (double)videoWidth / (double)videoHeight;
			double scale = (videoRatio > screenRatio) ? (screenHeight / (double)videoHeight) : (screenWidth / (double)videoWidth);
			videoView.Width = (double)videoWidth * scale;
			videoView.Height = (double)videoHeight * scale;
			videoView.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			videoView.VerticalAlignment = VerticalAlignment.Center;
			videoView.ClipToBounds = true;
			ResizeNativeVideoOutput();
		}
	}

	private void ResizeNativeVideoOutputToScreen()
	{
		if (_mediaPlayer != null && _mediaPlayer.Hwnd != IntPtr.Zero && User32.IsWindow(_mediaPlayer.Hwnd) && Screen != null)
		{
			IntPtr hwnd = _mediaPlayer.Hwnd;
			Rectangle bounds = Screen.Bounds;
			bool positioned = User32.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, bounds.Width, bounds.Height, SWP.NOZORDER | SWP.NOACTIVATE | SWP.NOOWNERZORDER);
			bool windowRect = GetWindowRect(hwnd, out var outputRect);
			Logger.Debug(string.Format("Native video bootstrap output: hwnd={0}, screenPixels={1}x{2}, setWindowPos={3}, outputRect={4}.", hwnd, bounds.Width, bounds.Height, positioned, windowRect ? outputRect.ToString() : "unavailable"), "WallpaperDiagnostic");
		}
	}

	private void ResizeNativeVideoOutput()
	{
		if (_mediaPlayer != null && _mediaPlayer.Hwnd != IntPtr.Zero && User32.IsWindow(_mediaPlayer.Hwnd))
		{
			videoView.UpdateLayout();
			Matrix? matrix = PresentationSource.FromVisual(videoView)?.CompositionTarget?.TransformToDevice;
			if (matrix.HasValue && videoView.ActualWidth > 0.0 && videoView.ActualHeight > 0.0)
			{
				System.Windows.Point origin = matrix.Value.Transform(new System.Windows.Point(0.0, 0.0));
				System.Windows.Point corner = matrix.Value.Transform(new System.Windows.Point(videoView.ActualWidth, videoView.ActualHeight));
				int outputWidth = Math.Max(1, (int)Math.Round(corner.X - origin.X));
				int outputHeight = Math.Max(1, (int)Math.Round(corner.Y - origin.Y));
				IntPtr hwnd = _mediaPlayer.Hwnd;
				bool positioned = User32.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, outputWidth, outputHeight, SWP.NOZORDER | SWP.NOACTIVATE | SWP.NOOWNERZORDER);
				bool windowRect = GetWindowRect(hwnd, out var outputRect);
				Logger.Debug(string.Format("Native video output: hwnd={0}, videoViewDip={1}x{2}, outputPixels={3}x{4}, setWindowPos={5}, outputRect={6}.", hwnd, videoView.ActualWidth, videoView.ActualHeight, outputWidth, outputHeight, positioned, windowRect ? outputRect.ToString() : "unavailable"), "WallpaperDiagnostic");
			}
		}
	}

	public void Pause(bool manual)
	{
		Settings.ManualPause = manual;
		ManualPauseChanged?.Invoke(this, manual);
		_playbackRequested = false;
		try
		{
			MediaPlayer?.Pause();
		}
		catch (Exception ex)
		{
			Logger.Debug("Pause VLC player failed: " + ex.Message, "DynamicWallpaper");
		}
		IsPlaying = false;
	}

	public void PauseAutomatically()
	{
		_playbackRequested = false;
		try
		{
			MediaPlayer?.Pause();
		}
		catch (Exception ex)
		{
			Logger.Debug("Pause VLC player failed: " + ex.Message, "DynamicWallpaper");
		}
		IsPlaying = false;
	}

	public void Play()
	{
		Settings.ManualPause = false;
		ManualPauseChanged?.Invoke(this, false);
		if (_mediaPlayer == null && File.Exists(_currentWallpaperPath))
		{
			ShowDynamicWallpaper(_currentWallpaperPath);
			return;
		}
		_playbackRequested = true;
		try
		{
			if (_mediaPlayer == null || !EnsureVideoOutputInitialized())
			{
				_playbackRequested = false;
				IsPlaying = false;
			}
			else
			{
				IsPlaying = _mediaPlayer.Play();
				if (!IsPlaying && TryFallbackFromHardwareDecoding(_currentWallpaperPath))
				{
					return;
				}
				if (IsPlaying)
				{
					ScheduleVideoLayoutRefresh();
				}
			}
		}
		catch (Exception ex)
		{
			Logger.Debug("Play VLC player failed: " + ex.Message, "DynamicWallpaper");
			IsPlaying = false;
		}
	}

	public void CloseWallpaper(bool refreshDesktop = true)
	{
		if (!Dispatcher.CheckAccess())
		{
			try
			{
				if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
				{
					Dispatcher.Invoke(() =>
					{
						CloseWallpaper(refreshDesktop);
					}, DispatcherPriority.Send);
				}
				return;
			}
			catch (Exception ex)
			{
				Logger.Debug("Close wallpaper window failed: " + ex.Message, "Wallpaper");
				return;
			}
		}
		IntPtr handle = new WindowInteropHelper(this).Handle;
		Logger.Debug($"CloseWallpaper begin: screen={Screen?.DeviceName}, layerInit={_desktopLayerInitialized}, visible={IsVisible}, window={WindowHelper.DescribeWindow(handle)}", "Wallpaper");
		if (handle != IntPtr.Zero && User32.IsWindow(handle))
		{
			User32.ShowWindow(handle, SW.HIDE);
		}
		SetWallpaperVisible(visible: false);
		DisposeWallpaperResources();
		if (new WindowInteropHelper(this).Handle == IntPtr.Zero)
		{
			Logger.Debug("CloseWallpaper: no window handle, skip Close", "Wallpaper");
			return;
		}
		try
		{
			Close();
		}
		catch (Exception ex)
		{
			Logger.Debug("Close wallpaper window failed: " + ex.Message, "Wallpaper");
		}
		if (handle != IntPtr.Zero && User32.IsWindow(handle))
		{
			User32.DestroyWindow(handle);
		}
		Logger.Debug("CloseWallpaper: Close() returned, windowAfterClose=" + WindowHelper.DescribeWindow(handle), "Wallpaper");
	}

	private bool EnsureDesktopLayerInitialized(bool force = false)
	{
		try
		{
			if (!force && _desktopLayerInitialized)
			{
				return true;
			}
			WindowInteropHelper helper = new WindowInteropHelper(this);
			IntPtr handle = helper.Handle;
			if (handle == IntPtr.Zero)
			{
				handle = helper.EnsureHandle();
			}
			if (handle == IntPtr.Zero)
			{
				return false;
			}
			WindowHelper.SetAltTabVisible(this, visible: false);
			bool attached = DesktopLayerHelper.TrySetWallpaperPerScreen(Screen, handle, out bool isSpecial);
			_desktopLayerInitialized = attached;
			Logger.Debug($"EnsureDesktopLayerInitialized: force={force}, success={attached}, special={isSpecial}, window={WindowHelper.DescribeWindow(handle)}", "Wallpaper");
			Logger.Debug($"Desktop layer result: screen={Screen?.DeviceName}, window={handle}, success={attached}, special={isSpecial}, visible={IsVisible}.", "WallpaperDiagnostic");
			return attached;
		}
		catch (Exception ex)
		{
			Logger.Debug("Initialize desktop wallpaper layer failed: " + ex.Message, "DynamicWallpaper");
			_desktopLayerInitialized = false;
			return false;
		}
	}

	private void ReleaseCurrentMedia(bool stopPlayer)
	{
		_playbackRequested = false;
		if (stopPlayer)
		{
			try
			{
				MediaPlayer?.Stop();
			}
			catch (Exception ex)
			{
				Logger.Debug("Stop VLC player failed: " + ex.Message, "DynamicWallpaper");
			}
		}
		if (_currentMedia != null)
		{
			_currentMedia.ParsedChanged -= Media_ParsedChanged;
			_currentMedia.Dispose();
			_currentMedia = null;
			_currentWallpaperPath = null;
		}
	}

	private void DisposeWallpaperResources()
	{
		if (!_resourcesDisposed)
		{
			_resourcesDisposed = true;
			IsPlaying = false;
			_playbackRequested = false;
			SetWallpaperVisible(visible: false);
			staticImage.Source = null;
			staticImage.Visibility = Visibility.Collapsed;
			videoView.Visibility = Visibility.Collapsed;
			ReleaseCurrentMedia(stopPlayer: true);
			try
			{
				MediaPlayer?.Dispose();
			}
			catch (Exception ex)
			{
				Logger.Debug("Dispose VLC player failed: " + ex.Message, "DynamicWallpaper");
			}
			MediaPlayer = null;
			try
			{
				_libVlc?.Dispose();
			}
			catch (Exception ex)
			{
				Logger.Debug("Dispose LibVLC failed: " + ex.Message, "DynamicWallpaper");
			}
			_libVlc = null;
			usesHardwareDecoding = false;
		}
	}

	protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(field, value))
		{
			return false;
		}
		field = value;
		OnPropertyChanged(propertyName);
		return true;
	}
}
