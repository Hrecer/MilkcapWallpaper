# 架构总览

```mermaid
flowchart LR
  UI[Vue 3 界面<br/>src/MilkcapWallpaper.Web] -->|postMessage / message| Bridge[PageWebBridge<br/>src/MilkcapWallpaper.Bridge]
  Bridge --> Hub[PageServiceHub / PageServices]
  Hub --> Catalog[CatalogLoader / MediaResolver]
  Hub --> Core[IWallpaperApplication]
  Core --> Window[WallpaperWindow + libVLC]
  Window --> Desktop[Win32 桌面层]
```

## 项目边界

| 项目 | 目标框架 | 职责 |
| --- | --- | --- |
| `MilkcapWallpaper` | `net10.0-windows` | 应用入口、托盘、配置、历史、WebView2 宿主、页面服务实现 |
| `MilkcapWallpaper.Web` | Vue 3 / Vite | 壁纸、历史、设置三个页面及通用组件 |
| `MilkcapWallpaper.Bridge` | `net10.0-windows` | WebView2 消息协议、DTO、页面事件 |
| `MilkcapWallpaper.Catalog` | `net10.0` | 从壁纸包读取分类与壁纸元数据 |
| `MilkcapWallpaper.Core.Abstractions` | `net10.0` | 应用接口、枚举、请求/结果模型 |
| `MilkcapWallpaper.Core.Desktop` | `net10.0-windows` | 多屏壁纸窗口、VLC 播放、自动暂停与桌面层 |

## 启动链路

1. `Program.cs` 通过 `SingleInstanceApp` 启用单实例，并把命令行交给 `App.RunApp`。
2. `App.OnStartup` 加载配置、初始化历史与壁纸包根目录，然后初始化 `PageServiceHub`。
3. `LoadViews` 按配置恢复上次壁纸、显示托盘图标，并创建 `PageHostWindow`。
4. `PageHostWindow` 初始化 WebView2，映射 `page.local`、`asset.example` 两个虚拟域名，并调用 `PageWebBridge.Attach`。
5. 浏览器加载 `https://page.local/index.html`；开发模式下加载 `http://localhost:5173/`。

命令行参数 `-WebPage` 用于从第二实例唤起页面，`-WebDev` 用于连接 Vite 开发服务器。

## 壁纸包与媒体

- 配置中的 `WallpaperPackPath` 决定壁纸包根目录。
- 根目录需要 `taxonomy.json` 提供 `schema` 与 `categories`。
- 每张壁纸位于 `library/<still|motion>/<id>/`，其中 `meta.json` 提供 `schema`、`id`、`kind`、`title`、`category`。
- 预览图使用条目目录下的 `poster.jpg`。
- 静态媒体命名 `still-<width>x<height>[.hq].jpg`，动态媒体命名 `video-<width>x<height>[.hq].mp4`；解析时按分辨率、HQ 标记、文件大小择优。

## 壁纸运行时

`WallpaperApplication.ApplyAsync` 会按屏幕创建或复用 `WallpaperWindow`。静态壁纸与动态壁纸均在桌面层 `WallpaperWindow` 中渲染——静态图通过 `Image` 控件贴附，动态视频由 `VlcRuntime` 初始化 `libvlc` 后在桌面层窗口播放。

运行时支持：

- 手动播放/暂停与托盘控制。
- 全屏或窗口最大化时自动暂停。
- 显示器配置变化、Explorer 重启后刷新壁纸窗口。
- 设置变化时重启动态壁纸以应用新的播放参数。

## 数据位置

| 文件 | 编码 | 说明 |
| --- | --- | --- |
| `%AppData%\奶盖壁纸\config.json` | UTF-16 | 启动项、壁纸包路径、播放设置等 |
| `%AppData%\奶盖壁纸\wallpaper-history.json` | UTF-8 | 最近 12 条壁纸记录 |
| `%AppData%\奶盖壁纸\WebView2` | - | WebView2 用户数据目录 |

配置与历史都通过 `AtomicConfigWriter` 写入临时文件后替换正式文件，并保留 `.bak` 备份。
