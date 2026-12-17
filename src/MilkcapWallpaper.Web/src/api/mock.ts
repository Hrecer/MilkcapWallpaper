// 开发环境且无 WebView2 宿主时，使用本地模拟数据提供桥接响应。
import type {
  DynamicWallpaperSettingsDto,
  GeneralSettingsDto,
  PageToastEventArgs,
  ToastKind,
  WallpaperDto,
  WallpaperKind,
  WallpaperPackStateDto,
  WallpaperPageStateDto,
} from '@/types/contract'

export type MockBridgeHandler = (method: string, params: Record<string, unknown>) => Promise<unknown>

type Emit = (message: { event: string; data: unknown }) => void

const INITIAL_VISIBLE = 12
const PAGE_STEP = 8
const PREVIEW_DELAY_MS = 1200

const CATEGORIES: Record<WallpaperKind, string[]> = {
  dynamic: ['动漫', '风景', '萌宠', '科幻', '游戏', '清新'],
  static: ['风景', '简约', '美女', '萌宠', '游戏', '护眼', '趣味'],
}

function combine(modifiers: string[], subjects: string[]): string[] {
  return modifiers.flatMap((modifier) => subjects.map((subject) => modifier + subject))
}

const NAMES: Record<WallpaperKind, Record<string, string[]>> = {
  dynamic: {
    动漫: combine(['樱花', '星河', '夏日', '雪夜', '月下'], ['少女', '少年', '物语', '奇遇']),
    风景: combine(['落日', '晨雾', '雨后', '星空', '初雪'], ['海岸', '山谷', '森林', '湖畔']),
    萌宠: combine(['慵懒', '好奇', '贪吃', '午睡', '撒娇'], ['橘猫', '柴犬', '布偶', '柯基']),
    科幻: combine(['霓虹', '赛博', '深空', '量子', '机械'], ['都市', '街道', '舰队', '之心']),
    游戏: combine(['像素', '峡谷', '末日', '魔法', '竞速'], ['冒险', '对决', '求生', '之夜']),
    清新: combine(['薄荷', '柠檬', '初夏', '晴空', '微风'], ['汽水', '物语', '日记', '漫步']),
  },
  static: {
    风景: combine(['碧海', '雪山', '云海', '极光', '古镇', '樱花', '秋林', '沙漠'], ['蓝天', '日出', '之夜', '烟雨']),
    简约: combine(['克莱因蓝', '莫兰迪', '极简', '几何', '留白', '原木'], ['渐变', '色块', '线条', '之境']),
    美女: combine(['午后', '街头', '海边', '黄昏', '清晨'], ['咖啡馆', '胶片', '剪影', '侧颜']),
    萌宠: combine(['慵懒', '好奇', '贪吃', '午睡', '撒娇'], ['橘猫', '柴犬', '布偶', '柯基']),
    游戏: combine(['幻想', '战场', '电玩', '龙之', '星际'], ['大陆', '余晖', '霓虹', '巢穴']),
    护眼: combine(['森林', '柔和', '远山', '湖畔', '雨后'], ['绿意', '晨光', '青黛', '薄雾']),
    趣味: [
      '暴富', '我爱学习', '坐椅待币', '事缓则圆', '好柿发生', '顺其自然',
      '如你所愿', '今日宜躺平', '好运连连', '快乐星球', '锦鲤附体', '逢考必过',
      '早日退休', '一夜暴富', '心想事成', '万事顺利',
    ],
  },
}

const delay = (ms: number) => new Promise<void>((resolve) => setTimeout(resolve, ms))

// 按分类配置的占位图（Unsplash 图片 ID），用于模拟壁纸预览数据。
const IMAGES: Record<string, string[]> = {
  风景: [
    'photo-1506744038136-46273834b3fb',
    'photo-1501785888041-af3ef285b470',
    'photo-1470770841072-f978cf4d019e',
    'photo-1441974231531-c6227db76b6e',
    'photo-1472214103451-9374bd1c798e',
    'photo-1519681393784-d120267933ba',
    'photo-1507525428034-b723cf961d3e',
    'photo-1493246507139-91e8fad9978e',
  ],
  动漫: [
    'photo-1618005182384-a83a8bd57fbe',
    'photo-1620641788421-7a1c342ea42e',
    'photo-1620121692029-d088224ddc74',
    'photo-1634017839464-5c339ebe3cb4',
    'photo-1614850523459-c2f4c699c52e',
    'photo-1604076913837-52ab5629fba9',
  ],
  萌宠: [
    'photo-1518791841217-8f162f1e1131',
    'photo-1514888286974-6c03e2ca1dba',
    'photo-1574158622682-e40e69881006',
    'photo-1548199973-03cce0bbc87b',
    'photo-1517849845537-4d257902454a',
    'photo-1583337130417-3346a1be7dee',
  ],
  科幻: [
    'photo-1462331940025-496dfbfc7564',
    'photo-1446776811953-b23d57bd21aa',
    'photo-1451187580459-43490279c0fa',
    'photo-1519608487953-e999c86e7455',
    'photo-1493711662062-fa541adb3fc8',
  ],
  游戏: [
    'photo-1550745165-9bc0b252726f',
    'photo-1493711662062-fa541adb3fc8',
    'photo-1519608487953-e999c86e7455',
    'photo-1462331940025-496dfbfc7564',
    'photo-1541701494587-cb58502866ab',
    'photo-1558591710-4b4a1ae0f04d',
  ],
  清新: [
    'photo-1502082553048-f009c37129b9',
    'photo-1501004318641-b39e6451bec6',
    'photo-1518495973542-4542c06a5843',
    'photo-1579546929518-9e396f3cc809',
    'photo-1487958449943-2429e8be8625',
  ],
  简约: [
    'photo-1487958449943-2429e8be8625',
    'photo-1579546929518-9e396f3cc809',
    'photo-1557682250-33bd709cbe85',
    'photo-1550859492-d5da9d8e45f3',
    'photo-1518495973542-4542c06a5843',
    'photo-1501004318641-b39e6451bec6',
  ],
  美女: [
    'photo-1494790108377-be9c29b29330',
    'photo-1500648767791-00dcc994a43e',
    'photo-1438761681033-6461ffad8d80',
    'photo-1524504388940-b1c1722653e1',
    'photo-1534528741775-53994a69daeb',
  ],
  护眼: [
    'photo-1502082553048-f009c37129b9',
    'photo-1501004318641-b39e6451bec6',
    'photo-1518495973542-4542c06a5843',
    'photo-1441974231531-c6227db76b6e',
    'photo-1507525428034-b723cf961d3e',
    'photo-1472214103451-9374bd1c798e',
  ],
  趣味: [
    'photo-1550745165-9bc0b252726f',
    'photo-1549490349-8643362247b5',
    'photo-1553356084-58ef4a67b2a7',
    'photo-1567095761054-7a02e69e5c43',
    'photo-1518791841217-8f162f1e1131',
    'photo-1579546929518-9e396f3cc809',
    'photo-1550684376-efcbd6e3f031',
    'photo-1583337130417-3346a1be7dee',
  ],
}

function makeItem(
  kind: WallpaperKind,
  catIndex: number,
  index: number,
  name: string,
  ready: boolean,
  imageUrl?: string,
): WallpaperDto {
  return {
    guid: `mock-${kind}-${catIndex}-${index}`,
    name,
    previewPath: imageUrl ?? `https://picsum.photos/seed/milkcap-${kind}-${catIndex}-${index}/544/306`,
    hasPreview: ready,
  }
}

export function createMockBridge(emit: Emit): MockBridgeHandler {
  const lists = new Map<string, WallpaperDto[]>()
  const visible = new Map<string, number>()
  const selectedByKind: Record<WallpaperKind, number> = { dynamic: 0, static: 0 }

  let kind: WallpaperKind = 'dynamic'
  let activeGuid: string | null = null
  const historyEntries: { kind: WallpaperKind; guid: string }[] = []
  let isSearchView = false
  let searchKeyword = ''
  let autoStart = false
  let autoUse = false
  const general: GeneralSettingsDto = { startWithoutOpenMain: false }
  let cacheBytes = 152 * 1024 * 1024 + 37 * 1024
  const packState: WallpaperPackStateDto = {
    path: '',
    isValid: false,
  }
  let dynamicSettings: DynamicWallpaperSettingsDto = {
    autoPauseWhenFullScreen: false,
    autoPauseWhenMaximized: false,
    enableAutoSleep: false,
  }

  const keyOf = (k: WallpaperKind, catIndex: number) => `${k}:${catIndex}`

  function listFor(k: WallpaperKind, catIndex: number): WallpaperDto[] {
    const key = keyOf(k, catIndex)
    let list = lists.get(key)
    if (!list) {
      const category = CATEGORIES[k][catIndex]
      const names = NAMES[k][category] ?? []
      const images = IMAGES[category] ?? []
      list = names.map((name, index) => {
        const photoId = images.length ? images[index % images.length] : undefined
        const url = photoId
          ? `https://images.unsplash.com/${photoId}?auto=format&fit=crop&w=544&q=60`
          : undefined
        return makeItem(k, catIndex, index, name, true, url)
      })
      lists.set(key, list)
      visible.set(key, INITIAL_VISIBLE)
    }
    return list
  }

  function locateItem(guid: string): { kind: WallpaperKind; item: WallpaperDto } | undefined {
    for (const [key, list] of lists.entries()) {
      const found = list.find((item) => item.guid === guid)
      if (found) return { kind: key.split(':')[0] as WallpaperKind, item: found }
    }
    return undefined
  }

  function recordHistory(itemKind: WallpaperKind, guid: string) {
    const index = historyEntries.findIndex((entry) => entry.guid === guid)
    if (index >= 0) historyEntries.splice(index, 1)
    historyEntries.unshift({ kind: itemKind, guid })
    if (historyEntries.length > 12) historyEntries.length = 12
  }

  function getHistoryState() {
    const items = historyEntries.flatMap((entry) => {
      const located = locateItem(entry.guid)
      if (!located) return []
      return [{ ...located.item, kind: located.kind, isAvailable: true }]
    })
    return { activeWallpaperGuid: activeGuid, items }
  }

  function toast(message: string, toastKind: ToastKind = 'info', durationSeconds = 2.5) {
    const data: PageToastEventArgs = { message, durationSeconds, kind: toastKind }
    emit({ event: 'toast', data })
  }

  function getState(): WallpaperPageStateDto {
    const selectedIndex = selectedByKind[kind]
    const categories = CATEGORIES[kind]
    let items: WallpaperDto[]
    let storageItems: WallpaperDto[]
    let isSearchEmpty = false

    if (isSearchView) {
      const matched: WallpaperDto[] = []
      categories.forEach((_, catIndex) => {
        for (const item of listFor(kind, catIndex)) {
          if (item.name.includes(searchKeyword)) matched.push(item)
        }
      })
      items = matched
      storageItems = matched
      isSearchEmpty = matched.length === 0
    } else {
      const key = keyOf(kind, selectedIndex)
      const list = listFor(kind, selectedIndex)
      storageItems = list
      items = list.slice(0, visible.get(key) ?? INITIAL_VISIBLE)
    }

    return {
      kind,
      isLoading: false,
      isSearchView,
      isSearchEmpty,
      searchKeyword,
      categories: [...categories],
      selectedCategoryIndex: selectedIndex,
      activeWallpaperGuid: activeGuid,
      items: items.map((item) => ({ ...item })),
      storageItems: storageItems.map((item) => ({ ...item })),
    }
  }

  return async function handle(method, params) {
    // 读取类调用立即返回，避免延迟导致过期快照覆盖当前状态。
    if (method === 'wallpaper.getState') return getState()
    if (method === 'wallpaper.getHistoryState') return getHistoryState()

    await delay(15 + Math.random() * 35)

    switch (method) {
      case 'debug.ping':
        return { pong: true, time: new Date().toLocaleString() }
      case 'debug.fireTestEvent':
        toast('来自后端的测试推送事件', 'success', 3)
        return null

      case 'shell.minimizeHost':
      case 'shell.toggleMaximizeHost':
      case 'shell.beginDragHost':
        return null
      case 'shell.closeHost':
        toast('预览模式：已模拟隐藏到托盘', 'info')
        return null

      case 'config.getAutoSetWallpaperOnStart':
        return autoUse
      case 'config.setAutoSetWallpaperOnStart':
        autoUse = Boolean(params.value)
        return null

      case 'wallpaper.switchType':
        await delay(50)
        kind = params.kind === 'static' ? 'static' : 'dynamic'
        return null
      case 'wallpaper.selectCategory': {
        await delay(50)
        const max = Math.max(0, CATEGORIES[kind].length - 1)
        const index = Math.min(Math.max(0, Number(params.index ?? 0)), max)
        selectedByKind[kind] = index
        visible.set(keyOf(kind, index), INITIAL_VISIBLE)
        return null
      }
      case 'wallpaper.search':
        await delay(60)
        searchKeyword = String(params.keyword ?? '').trim()
        isSearchView = true
        return null
      case 'wallpaper.exitSearch':
        await delay(40)
        isSearchView = false
        searchKeyword = ''
        return null
      case 'wallpaper.loadNextPage': {
        await delay(100)
        const catIndex = selectedByKind[kind]
        const key = keyOf(kind, catIndex)
        const list = listFor(kind, catIndex)
        const current = visible.get(key) ?? INITIAL_VISIBLE
        if (current >= list.length) return null
        const nextCount = Math.min(current + PAGE_STEP, list.length)
        const appended = list.slice(current, nextCount)
        // 新条目初始不携带预览，后台加载完成后再更新预览状态。
        for (const item of appended) item.hasPreview = false
        visible.set(key, nextCount)
        window.setTimeout(() => {
          for (const item of appended) item.hasPreview = true
        }, PREVIEW_DELAY_MS)
        return null
      }
      case 'wallpaper.setWallpaper': {
        const located = locateItem(String(params.guid ?? ''))
        if (!located) return false
        activeGuid = located.item.guid
        recordHistory(located.kind, located.item.guid)
        toast('壁纸设置成功', 'success')
        return true
      }
      case 'wallpaper.stopWallpaper':
        activeGuid = null
        toast('已停止播放壁纸', 'info', 2)
        return null
      case 'wallpaper.previewWallpaper': {
        const located = locateItem(String(params.guid ?? ''))
        if (!located) return false
        activeGuid = located.item.guid
        recordHistory(located.kind, located.item.guid)
        toast(`预览“${located.item.name}”壁纸成功`, 'success', 2)
        return true
      }
      case 'wallpaper.clearHistory':
        historyEntries.length = 0
        toast('历史记录已清空', 'success')
        return null

      case 'settings.checkAutoStart':
        return autoStart
      case 'settings.setAutoStart':
        autoStart = Boolean(params.enable)
        return null
      case 'settings.getWallpaperCacheState':
        return { sizeBytes: cacheBytes }
      case 'settings.clearWallpaperCache':
        await delay(600)
        cacheBytes = 0
        return null
      case 'settings.getWallpaperPackState':
        return { ...packState }
      case 'settings.chooseWallpaperPackPath':
        await delay(300)
        packState.path = 'Wallpapers'
        packState.isValid = true
        return { ...packState }
      case 'settings.getDynamicWallpaperSettings':
        return { ...dynamicSettings }
      case 'settings.setDynamicWallpaperSettings': {
        const next = params.settings as Partial<DynamicWallpaperSettingsDto> | undefined
        if (next) dynamicSettings = { ...dynamicSettings, ...next }
        return null
      }
      case 'settings.getGeneralState':
        return { ...general }
      case 'settings.setGeneralField': {
        const field = String(params.field ?? '')
        if (field in general) {
          ;(general as unknown as Record<string, unknown>)[field] = params.value
        }
        return null
      }

      default:
        throw new Error(`Unknown bridge method: ${method}`)
    }
  }
}
