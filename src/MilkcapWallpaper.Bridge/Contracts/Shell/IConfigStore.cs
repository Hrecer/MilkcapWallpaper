using System.Threading.Tasks;

namespace MilkcapWallpaper.Bridge.Shell;

// 页面侧配置访问接口。config.json 的持久化模型保持不变，读写通过此接口投影的 DTO 完成。
public interface IConfigStore
{
	Task<bool> GetAutoSetWallpaperOnStartAsync();

	Task SetAutoSetWallpaperOnStartAsync(bool value);
}
