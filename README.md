# 奶盖壁纸

Windows 桌面壁纸应用：WPF + WebView2 提供桌面壳层，Vue 3 + Vite 提供界面；静态壁纸与动态壁纸均在桌面层 `WallpaperWindow` 窗口中渲染——静态图通过 `Image` 控件贴附，动态视频通过 libVLC 播放。

## 快速开始

| 场景 | 操作 |
| --- | --- |
| 构建 | `dotnet build src/MilkcapWallpaper/MilkcapWallpaper.csproj -c Debug` |
| 启动程序 | `src\MilkcapWallpaper\bin\Debug\net10.0-windows\MilkcapWallpaper.exe` |

需要 .NET 10 SDK、Node.js 20+ 与 WebView2 Runtime。前端产物缺失或源码有更新时，.NET 构建会自动执行 `npm ci` 与 `npm run build` 并复制到运行目录。动态壁纸依赖输出目录中的 `libvlc\win-x64\libvlc.dll` 和 `libvlccore.dll`。

## 界面开发

```bash
cd src/MilkcapWallpaper.Web
npm ci
npm run dev
```

Vite 默认监听 `127.0.0.1:5173`。用 `MilkcapWallpaper.exe -WebDev` 启动宿主，WebView2 会直接加载本地开发服务器。

`npm run build` 会把前端产物输出到 `src/MilkcapWallpaper/wwwroot`；直接执行 .NET 构建时也会按需自动完成这一步并复制到运行目录。

## 目录结构

| 目录 | 职责 |
| --- | --- |
| `src/MilkcapWallpaper` | WPF 入口、托盘、配置/历史、WebView2 宿主、页面服务 |
| `src/MilkcapWallpaper.Web` | Vue 3 界面、路由、Pinia 状态、桥接客户端 |
| `src/MilkcapWallpaper.Bridge` | WebView2 RPC、DTO、事件定义 |
| `src/MilkcapWallpaper.Catalog` | 壁纸包扫描、分类、媒体文件解析 |
| `src/MilkcapWallpaper.Core.Abstractions` | 跨层契约与模型 |
| `src/MilkcapWallpaper.Core.Desktop` | 壁纸窗口、libVLC 播放、Win32 桌面层交互 |
| `docs` | 架构、开发与桥接协议文档 |

## 文档

- [架构总览](docs/ARCHITECTURE.md)
- [开发指南](docs/DEVELOPMENT.md)
- [WebView2 桥接协议](docs/BRIDGE.md)
