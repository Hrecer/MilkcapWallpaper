# WebView2 桥接协议

前端与桌面宿主通过 WebView2 的 `window.chrome.webview.postMessage` / `message` 事件通信。JSON 字段统一使用 `camelCase`。

## 消息格式

请求：

```json
{ "id": 1, "method": "wallpaper.getState", "params": { "kind": "dynamic" } }
```

成功响应：

```json
{ "id": 1, "ok": true, "result": {} }
```

失败响应：

```json
{ "id": 1, "ok": false, "error": { "message": "error", "type": "Exception" } }
```

后端推送：

```json
{ "event": "toast", "data": { "message": "设置成功", "kind": "success", "durationSeconds": 3 } }
```

## 方法

| 分组 | 方法 |
| --- | --- |
| 调试 | `debug.ping`、`debug.fireTestEvent` |
| 宿主窗口 | `shell.minimizeHost`、`shell.toggleMaximizeHost`、`shell.beginDragHost`、`shell.closeHost` |
| 配置 | `config.getAutoSetWallpaperOnStart`、`config.setAutoSetWallpaperOnStart` |
| 壁纸 | `wallpaper.getState`、`wallpaper.switchType`、`wallpaper.selectCategory`、`wallpaper.search`、`wallpaper.exitSearch`、`wallpaper.loadNextPage`、`wallpaper.getPreviewMedia`、`wallpaper.setWallpaper`、`wallpaper.stopWallpaper`、`wallpaper.getHistoryState`、`wallpaper.clearHistory` |
| 设置 | `settings.checkAutoStart`、`settings.setAutoStart`、`settings.getWallpaperCacheState`、`settings.clearWallpaperCache`、`settings.getWallpaperPackState`、`settings.chooseWallpaperPackPath`、`settings.getDynamicWallpaperSettings`、`settings.setDynamicWallpaperSettings`、`settings.getGeneralState`、`settings.setGeneralField` |

## 事件

| 事件 | 触发时机 | 前端处理 |
| --- | --- | --- |
| `ready` | `PageWebBridge.Attach` 完成 | `connection` store 调用 `debug.ping` 检查连接 |
| `toast` | 宿主或页面服务发出提示 | `toast` store 显示浮动通知 |
| `wallpaperStateChanged` | 壁纸应用状态变化 | 页面刷新壁纸/历史状态 |

`wallpaper.getPreviewMedia` 按需返回预览浮层所需的大图与媒体 URL（不修改桌面）；`wallpaper.setWallpaper` 才会真正应用壁纸。

## 代码位置

- `src/MilkcapWallpaper.Bridge/Bridge/PageWebBridge.cs`：命令注册、序列化、消息收发
- `src/MilkcapWallpaper.Bridge/Bridge/PageEventSink.cs`：后端事件源
- `src/MilkcapWallpaper.Web/src/api/bridge.ts`：请求匹配、事件订阅
- `src/MilkcapWallpaper.Web/src/api/index.ts`：强类型 API 入口
- `src/MilkcapWallpaper.Web/src/types/contract.ts`：前端 DTO 与 API 类型

新增方法时需要同时更新后端命令表、前端 API 与类型定义。
