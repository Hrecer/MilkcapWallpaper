namespace MilkcapWallpaper.Bridge.Shell;

// 宿主窗口 chrome 操作（最小化/最大化/拖动/关闭），由主应用实现
public interface IHostWindow
{
	void Minimize();

	void ToggleMaximize();

	void BeginDrag();

	void Hide();

	void Close();
}
