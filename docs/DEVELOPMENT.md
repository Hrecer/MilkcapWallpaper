# 开发指南

## 环境要求

- Windows x64
- .NET 10 SDK
- Node.js 20+
- WebView2 Runtime
- `libvlc\win-x64` 运行时文件（由 `VideoLAN.LibVLC.Windows` 还原到输出目录）

## 常用命令

在仓库根目录执行：

| 命令 | 作用 |
| --- | --- |
| `dotnet build src/MilkcapWallpaper/MilkcapWallpaper.csproj -c Debug` | 构建桌面应用（前端产物缺失或源码有更新时自动安装依赖并构建前端） |
| `dotnet build MilkcapWallpaper.slnx -c Release` | 构建整个解决方案 |

在 `src/MilkcapWallpaper.Web` 执行：

| 命令 | 作用 |
| --- | --- |
| `npm ci` | 安装锁定依赖 |
| `npm run dev` | 启动 Vite 开发服务器（127.0.0.1:5173） |
| `npm run build` | 类型检查并输出到 `src/MilkcapWallpaper/wwwroot` |
| `npm run lint` | ESLint 检查 |
| `npm run format` | Prettier 格式化 |

## 开发模式

```bash
# 终端 1
cd src/MilkcapWallpaper.Web && npm run dev

# 终端 2
src\MilkcapWallpaper\bin\Debug\net10.0-windows\MilkcapWallpaper.exe -WebDev
```

开发模式下：

- 页面来自 `http://localhost:5173/`。
- `window.__pageWeb` 暴露 `call`、`on`、`eventLog`、`api`、`settings`、`wallpaper`。
- `eventLog` 最多保留最近 200 条桥接消息。
- 页面需要 WebView2 宿主提供的原生桥，请通过上述 `-WebDev` 方式运行。

`src/MilkcapWallpaper/wwwroot` 存放已构建前端产物。.NET 构建会检测 `src` 等前端输入的变化并自动重新执行 `npm ci` / `npm run build`，修改前端布局后直接构建 .NET 项目即可；单独调试前端时仍可在 `src/MilkcapWallpaper.Web` 手动执行这些命令。

## 调试提示

- 重新构建前请从托盘退出程序，避免输出 EXE 被占用。
- 前端产物带内容哈希；构建目标 `CleanStaleWwwroot` 会在 .NET 构建前清理输出目录中的旧 `wwwroot`，`CopyWwwroot` 再把最新产物复制过去。
- 缺少 `wwwroot` 时 `PageHostWindow` 会提示缺少页面资源并关闭页面宿主。
- 缺少 WebView2 Runtime 时，`PageHostWindow` 会提示并关闭页面宿主。
- 缺少 `libvlc.dll` / `libvlccore.dll` 时，动态壁纸应用失败；静态壁纸不受影响。
- 修改桥接方法时需同步更新 `PageWebBridge.cs`、`src/api/index.ts` 和 `src/types/contract.ts`。
