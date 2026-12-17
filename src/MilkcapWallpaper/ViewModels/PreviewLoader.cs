using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MilkcapWallpaper.Catalog;
using MilkcapWallpaper.Models;

namespace MilkcapWallpaper.ViewModels;

internal sealed class PreviewLoader
{
	private CancellationTokenSource cts = new CancellationTokenSource();

	public void Cancel()
	{
		cts.Cancel();
		cts.Dispose();
		cts = new CancellationTokenSource();
	}

	public Task LoadAsync(IEnumerable<WallpaperInfo> infos, int startIndex)
	{
		return LoadAsync(infos, startIndex, cts.Token);
	}

	private async Task LoadAsync(IEnumerable<WallpaperInfo> infos, int startIndex, CancellationToken token)
	{
		if (infos == null)
		{
			return;
		}
		int count = infos.Count();
		int endIndex = Math.Min(startIndex + 20, count - 1);
		for (int i = startIndex; i <= endIndex; i++)
		{
			if (token.IsCancellationRequested)
			{
				break;
			}
			await infos.ElementAt(i).EnsurePreviewAsync();
		}
	}

	public void ReleaseAll(IEnumerable<WallpaperInfo> infos)
	{
		if (infos == null)
		{
			return;
		}
		foreach (WallpaperInfo item in infos.ToList())
		{
			item?.ReleasePreview();
		}
	}
}
