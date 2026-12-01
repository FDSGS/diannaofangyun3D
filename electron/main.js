const { app, BrowserWindow, Menu, ipcMain, clipboard, shell, screen, session, net, globalShortcut } = require('electron');
const path = require('node:path');
const fs = require('node:fs');

const ROOT = path.join(__dirname, '..');
const REPO = 'FDSGS/diannaofangyun3D';
const REPO_URL = `https://github.com/${REPO}`;
const RELEASES_URL = `${REPO_URL}/releases`;
const API_URL = `https://api.github.com/repos/${REPO}/releases/latest`;
const ATOM_URL = `${REPO_URL}/releases.atom`;

const THEME_BACKGROUNDS = { light: '#E9ECEA', mist: '#CBD2CE', dark: '#161A18' };

const DEFAULT_SETTINGS = {
  theme: 'mist',
  overlayOn: true,
  autoFullscreen: false,
  preset: 'fps',
  vignette: 0.4,
  sideMask: 0.25,
  crosshair: true,
  crossType: 'dot',
  crossSize: 18,
  crossOpacity: 0.85,
  horizon: false,
  horizonPos: 0.5,
  horizonOpacity: 0.5,
  warm: false,
  warmStrength: 0.45,
  breathing: false,
  breathRate: 5,
  restEnabled: true,
  restMinutes: 20,
  seenGuide: false
};

if (process.platform === 'win32') app.setAppUserModelId('com.calmsight.app');

/* ---------- 安装器指定缓存 / 数据目录（与个人工作台一致） ---------- */

function readInstallerStorage() {
  if (process.platform !== 'win32' || !app.isPackaged) return null;

  try {
    const buffer = fs.readFileSync(path.join(path.dirname(process.execPath), 'storage.ini'));
    let text;
    if (buffer[0] === 0xFF && buffer[1] === 0xFE) {
      text = buffer.subarray(2).toString('utf16le');
    } else {
      text = buffer.toString('utf8').replace(/^\uFEFF/, '');
      if (text.includes('\0')) text = buffer.toString('utf16le').replace(/^\uFEFF/, '');
    }

    const config = {};
    let section = '';
    for (const rawLine of text.split(/\r?\n/)) {
      const line = rawLine.trim();
      if (!line || line.startsWith(';') || line.startsWith('#')) continue;
      const sectionMatch = /^\[([^\]]+)\]$/.exec(line);
      if (sectionMatch) {
        section = sectionMatch[1].toLowerCase();
        continue;
      }
      const separator = line.indexOf('=');
      if (section === 'storage' && separator > 0) {
        config[line.slice(0, separator).trim()] = line.slice(separator + 1).trim();
      }
    }
    return config;
  } catch (error) {
    return null;
  }
}

function normalizeConfiguredPath(value) {
  if (typeof value !== 'string') return null;
  const trimmed = value.trim();
  if (!path.win32.isAbsolute(trimmed)) return null;
  const normalized = path.win32.normalize(trimmed);
  return path.win32.dirname(normalized) === normalized ? null : normalized;
}

function directoryHasEntries(directory) {
  try {
    return fs.readdirSync(directory).length > 0;
  } catch (error) {
    if (error.code === 'ENOENT') return false;
    throw error;
  }
}

function prepareDataDirectory(target, previous) {
  if (target.toLowerCase() === previous.toLowerCase()) {
    fs.mkdirSync(target, { recursive: true });
    return target;
  }

  const parent = path.dirname(target);
  if (!fs.existsSync(parent)) fs.mkdirSync(parent, { recursive: true });
  if (directoryHasEntries(target) || !directoryHasEntries(previous)) {
    fs.mkdirSync(target, { recursive: true });
    return target;
  }

  const staging = `${target}.migrating-${process.pid}`;
  fs.mkdirSync(staging, { recursive: true });
  try {
    for (const name of ['Local Storage', 'settings.json']) {
      const source = path.join(previous, name);
      if (fs.existsSync(source)) {
        fs.cpSync(source, path.join(staging, name), { recursive: true, force: false, errorOnExist: true });
      }
    }
    if (fs.existsSync(target)) {
      if (directoryHasEntries(target)) throw new Error('目标数据目录不为空');
      fs.rmdirSync(target);
    }
    fs.renameSync(staging, target);
    return target;
  } catch (error) {
    fs.rmSync(staging, { recursive: true, force: true });
    throw error;
  }
}

function redirectCacheDirectory(dataDir, cacheDir, name) {
  const target = path.join(cacheDir, name);
  const link = path.join(dataDir, name);
  fs.mkdirSync(target, { recursive: true });

  try {
    const stat = fs.lstatSync(link);
    if (stat.isSymbolicLink()) {
      const current = fs.readlinkSync(link).replace(/^\\\\\?\\/, '');
      const normalizeLink = value => path.win32.normalize(value).replace(/[\\/]+$/, '').toLowerCase();
      if (normalizeLink(current) === normalizeLink(target)) return;
      fs.rmdirSync(link);
    } else {
      // 只清理可再生缓存，不触碰设置文件。
      fs.rmSync(link, { recursive: true, force: true });
    }
  } catch (error) {
    if (error.code !== 'ENOENT') throw error;
  }
  fs.symlinkSync(target, link, 'junction');
}

let configuredCacheDir = null;

function configureInstalledStorage() {
  const config = readInstallerStorage();
  if (!config) return;

  const previousUserData = app.getPath('userData');
  const previousSessionData = app.getPath('sessionData');
  const dataDir = normalizeConfiguredPath(config.DataDir);
  const cacheDir = normalizeConfiguredPath(config.CacheDir);
  let activeDataDir = previousUserData;

  if (dataDir) {
    try {
      const prepared = prepareDataDirectory(dataDir, previousUserData);
      app.setPath('userData', prepared);
      app.setPath('sessionData', prepared);
      activeDataDir = prepared;
    } catch (error) {
      try {
        app.setPath('userData', previousUserData);
        app.setPath('sessionData', previousSessionData);
      } catch (restoreError) {}
      console.warn('无法使用自定义数据目录，已保留原目录：', error.message);
    }
  }

  if (cacheDir) {
    try {
      fs.mkdirSync(cacheDir, { recursive: true });
      for (const name of ['Cache', 'Code Cache', 'GPUCache', 'DawnGraphiteCache', 'DawnWebGPUCache']) {
        try {
          redirectCacheDirectory(activeDataDir, cacheDir, name);
        } catch (error) {
          console.warn(`无法重定向 ${name}：`, error.message);
        }
      }
      configuredCacheDir = cacheDir;
    } catch (error) {
      console.warn('无法使用自定义缓存目录，已保留原目录：', error.message);
    }
  }
}

configureInstalledStorage();

/* ---------- 设置存储 ---------- */

let settings = Object.assign({}, DEFAULT_SETTINGS);

function settingsFilePath() {
  return path.join(app.getPath('userData'), 'settings.json');
}

function readSettingsFile() {
  try {
    const raw = JSON.parse(fs.readFileSync(settingsFilePath(), 'utf8'));
    return raw && typeof raw === 'object' ? raw : {};
  } catch (error) {
    return {};
  }
}

function writeSettingsFile(patch) {
  const next = Object.assign({}, settings, patch, {
    autoLaunch: getAutoLaunch(),
    schemaVersion: 2
  });
  settings = next;
  try {
    fs.mkdirSync(path.dirname(settingsFilePath()), { recursive: true });
    fs.writeFileSync(settingsFilePath(), JSON.stringify(next, null, 2));
  } catch (error) {
    console.warn('无法保存设置：', error.message);
  }
  return settings;
}

function getAutoLaunch() {
  try {
    return app.getLoginItemSettings().openAtLogin;
  } catch (error) {
    return false;
  }
}

function setAutoLaunch(enabled) {
  const openAtLogin = !!enabled;
  if (app.isPackaged) {
    const options = { openAtLogin };
    if (process.platform === 'win32') {
      options.path = process.execPath;
    }
    try {
      app.setLoginItemSettings(options);
    } catch (error) {
      console.warn('无法设置开机启动：', error.message);
    }
  }
  return getAutoLaunch();
}

const storedSettings = readSettingsFile();
// 旧版本默认“只在全屏显示”，升级后改为常驻显示；用户之后手动开启仍会保留。
if (storedSettings.schemaVersion !== 2) storedSettings.autoFullscreen = false;
settings = Object.assign({}, DEFAULT_SETTINGS, storedSettings, {
  autoLaunch: getAutoLaunch(),
  schemaVersion: 2
});

/* ---------- 窗口 ---------- */

let mainWin = null;
let overlayWin = null;
let previewUntil = 0;

function broadcast(channel, payload) {
  for (const win of BrowserWindow.getAllWindows()) {
    if (!win.isDestroyed()) win.webContents.send(channel, payload);
  }
}

function createMainWindow(hidden) {
  const win = new BrowserWindow({
    width: 1180,
    height: 790,
    minWidth: 1040,
    minHeight: 700,
    backgroundColor: THEME_BACKGROUNDS[settings.theme] || THEME_BACKGROUNDS.mist,
    show: !hidden,
    frame: false,
    title: '静视',
    icon: path.join(ROOT, 'assets', 'icon-light.ico'),
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      spellcheck: false
    }
  });

  win.loadFile(path.join(ROOT, 'index.html'));
  mainWin = win;

  win.on('closed', () => {
    if (mainWin === win) mainWin = null;
    app.quit();
  });

  if (!hidden) win.focus();

  const pushState = () => {
    if (!win.isDestroyed()) win.webContents.send('win:state', { maximized: win.isMaximized() });
  };
  win.on('maximize', pushState);
  win.on('unmaximize', pushState);
  win.on('enter-full-screen', pushState);
  win.on('leave-full-screen', pushState);

  win.webContents.setWindowOpenHandler(({ url }) => {
    shell.openExternal(url);
    return { action: 'deny' };
  });

  win.on('page-title-updated', event => event.preventDefault());

  win.webContents.on('did-finish-load', () => {
    sendOverlayStatus();
  });
}

function showMain() {
  if (!mainWin || mainWin.isDestroyed()) {
    createMainWindow(false);
    return;
  }
  if (mainWin.isMinimized()) mainWin.restore();
  mainWin.show();
  mainWin.focus();
}

/* ---------- 全屏前台窗口检测 ---------- */

let fullscreenProbe = null;

function initFullscreenProbe() {
  if (process.platform !== 'win32') return;
  try {
    const koffi = require('koffi');
    const RECT = koffi.struct('RECT', { left: 'int32', top: 'int32', right: 'int32', bottom: 'int32' });
    const MONITORINFO = koffi.struct('MONITORINFO', {
      cbSize: 'uint32',
      rcMonitor: RECT,
      rcWork: RECT,
      dwFlags: 'uint32'
    });
    const user32 = koffi.load('user32.dll');
    const GetForegroundWindow = user32.func('void *GetForegroundWindow()');
    const GetWindowRect = user32.func('bool GetWindowRect(void *hWnd, _Out_ RECT *rect)');
    const GetWindowThreadProcessId = user32.func('uint32 GetWindowThreadProcessId(void *hWnd, _Out_ uint32 *pid)');
    const MonitorFromWindow = user32.func('void *MonitorFromWindow(void *hWnd, uint32 flags)');
    const GetMonitorInfoW = user32.func('bool GetMonitorInfoW(void *hMonitor, _Inout_ MONITORINFO *info)');
    const IsWindowVisible = user32.func('bool IsWindowVisible(void *hWnd)');

    fullscreenProbe = () => {
      const hwnd = GetForegroundWindow();
      if (!hwnd) return false;
      const pid = [0];
      GetWindowThreadProcessId(hwnd, pid);
      if (pid[0] === process.pid) return false;
      if (!IsWindowVisible(hwnd)) return false;

      const rect = { left: 0, top: 0, right: 0, bottom: 0 };
      if (!GetWindowRect(hwnd, rect)) return false;

      const monitor = MonitorFromWindow(hwnd, 2);
      if (!monitor) return false;
      const info = { cbSize: 40 };
      if (!GetMonitorInfoW(monitor, info)) return false;

      const m = info.rcMonitor;
      const tol = 2;
      return rect.left <= m.left + tol &&
        rect.top <= m.top + tol &&
        rect.right >= m.right - tol &&
        rect.bottom >= m.bottom - tol;
    };
  } catch (error) {
    console.warn('全屏检测不可用：', error.message);
    fullscreenProbe = null;
  }
}

/* ---------- 覆盖层 ---------- */

function createOverlay() {
  const display = screen.getPrimaryDisplay();
  const { x, y, width, height } = display.bounds;

  overlayWin = new BrowserWindow({
    x,
    y,
    width,
    height,
    frame: false,
    transparent: true,
    backgroundColor: '#00000000',
    resizable: false,
    movable: false,
    minimizable: false,
    maximizable: false,
    fullscreenable: false,
    skipTaskbar: true,
    focusable: false,
    hasShadow: false,
    show: false,
    alwaysOnTop: true,
    title: '静视遮罩',
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      backgroundThrottling: false
    }
  });

  overlayWin.setIgnoreMouseEvents(true, { forward: true });
  overlayWin.setAlwaysOnTop(true, 'screen-saver');
  overlayWin.setVisibleOnAllWorkspaces(true, { visibleOnFullScreen: true });

  overlayWin.loadFile(path.join(ROOT, 'overlay.html'));

  overlayWin.webContents.on('did-finish-load', () => {
    refreshOverlay();
  });

  overlayWin.on('closed', () => {
    overlayWin = null;
  });
}

function overlayShouldShow() {
  if (Date.now() < previewUntil) return true;
  if (!settings.overlayOn) return false;
  if (!settings.autoFullscreen) return true;
  if (!fullscreenProbe) return true;
  return fullscreenProbe();
}

function refreshOverlay() {
  if (!overlayWin || overlayWin.isDestroyed()) return;

  const display = screen.getPrimaryDisplay().bounds;
  const bounds = overlayWin.getBounds();
  if (bounds.width !== display.width || bounds.height !== display.height ||
      bounds.x !== display.x || bounds.y !== display.y) {
    overlayWin.setBounds(display);
  }

  const show = overlayShouldShow();
  if (show) {
    if (!overlayWin.isVisible()) overlayWin.showInactive();
    overlayWin.setAlwaysOnTop(true, 'screen-saver');
  } else if (overlayWin.isVisible()) {
    overlayWin.hide();
  }
  sendOverlayStatus();
}

function sendOverlayStatus() {
  const visible = !!(overlayWin && !overlayWin.isDestroyed() && overlayWin.isVisible());
  const payload = {
    on: !!settings.overlayOn,
    visible,
    preview: Date.now() < previewUntil,
    autoFullscreen: !!settings.autoFullscreen,
    probe: !!fullscreenProbe
  };
  broadcast('overlay:status', payload);
}

function toggleOverlay() {
  writeSettingsFile({ overlayOn: !settings.overlayOn });
  applySettings();
}

function applySettings() {
  refreshOverlay();
  broadcast('settings:changed', settings);
}

/* ---------- 更新检查 ---------- */

function normalizeVersion(value) {
  return String(value || '').trim().replace(/^v/i, '');
}

function compareVersions(a, b) {
  const pa = normalizeVersion(a).split(/[.+-]/).map(n => parseInt(n, 10) || 0);
  const pb = normalizeVersion(b).split(/[.+-]/).map(n => parseInt(n, 10) || 0);
  const len = Math.max(pa.length, pb.length);
  for (let i = 0; i < len; i += 1) {
    const x = pa[i] || 0;
    const y = pb[i] || 0;
    if (x > y) return 1;
    if (x < y) return -1;
  }
  return 0;
}

async function fetchWithTimeout(url, options, timeoutMs) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs || 9000);
  try {
    return await net.fetch(url, Object.assign({ signal: controller.signal }, options || {}));
  } finally {
    clearTimeout(timer);
  }
}

function withCacheBust(url) {
  return `${url}${url.includes('?') ? '&' : '?'}cb=${Date.now()}`;
}

function errorText(error) {
  if (!error) return '未知错误';
  if (error.name === 'AbortError') return '请求超时';
  return error.message || String(error);
}

function decodeXml(value) {
  return String(value || '')
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .replace(/&quot;/g, '"')
    .replace(/&#39;/g, "'")
    .replace(/&amp;/g, '&');
}

async function fetchText(url, headers, timeoutMs) {
  const res = await fetchWithTimeout(withCacheBust(url), {
    cache: 'no-store',
    headers: Object.assign({
      'User-Agent': 'CalmSight',
      'Cache-Control': 'no-cache',
      Pragma: 'no-cache'
    }, headers || {})
  }, timeoutMs);
  const text = await res.text();
  return { status: res.status, ok: res.ok, url: res.url || '', text: text || '' };
}

// Atom 订阅源不受 GitHub API 限流影响，作为版本号的主来源。
function parseAtomRelease(text) {
  if (typeof text !== 'string' || !text.includes('<entry')) return null;
  const entryMatch = /<entry>([\s\S]*?)<\/entry>/.exec(text);
  const scope = entryMatch ? entryMatch[1] : text;
  const titleMatch = /<title[^>]*>([\s\S]*?)<\/title>/.exec(scope);
  if (!titleMatch) return null;
  const tag = decodeXml(titleMatch[1]).trim();
  if (!tag) return null;
  const linkMatch = /<link[^>]*href="([^"]+)"/.exec(scope);
  return { tag, url: linkMatch ? decodeXml(linkMatch[1]) : '' };
}

async function fetchGithubRelease() {
  const current = app.getVersion();
  const failures = [];
  let sawNoRelease = false;
  let latestTag = '';
  let latestUrl = '';
  let notes = '';
  let publishedAt = '';

  // 1) Atom 订阅源：稳定、无匿名限流，优先读取版本号。
  try {
    const res = await fetchText(ATOM_URL, {
      Accept: 'application/atom+xml, application/xml;q=0.9, */*;q=0.8'
    });
    if (res.status === 404) {
      sawNoRelease = true;
    } else if (res.ok) {
      const parsed = parseAtomRelease(res.text);
      if (parsed) {
        latestTag = normalizeVersion(parsed.tag);
        latestUrl = parsed.url;
      } else if (!res.text.includes('<entry')) {
        // 订阅源正常返回但没有条目，说明确实还没有发布。
        sawNoRelease = true;
      } else {
        failures.push('订阅源内容无法解析');
      }
    } else {
      failures.push(`订阅源 HTTP ${res.status}`);
    }
  } catch (error) {
    failures.push(`订阅源 ${errorText(error)}`);
  }

  // 2) GitHub API：补充更新说明、发布时间与页面地址；也能独立给出最新版本。
  try {
    const res = await fetchText(API_URL, { Accept: 'application/vnd.github+json' });
    if (res.status === 404) {
      sawNoRelease = true;
    } else if (res.ok) {
      let data = null;
      try {
        data = JSON.parse(res.text);
      } catch (error) {
        data = null;
      }
      if (data && !data.draft && !data.prerelease) {
        const tag = normalizeVersion(data.tag_name || data.name || '');
        if (tag && (!latestTag || compareVersions(tag, latestTag) > 0)) {
          latestTag = tag;
          latestUrl = data.html_url || latestUrl;
        }
        if (!latestUrl && data.html_url) latestUrl = data.html_url;
        notes = String(data.body || '').slice(0, 1500);
        publishedAt = data.published_at || '';
      } else if (data) {
        failures.push('接口只返回了草稿或预发布版本');
      } else {
        failures.push('接口返回内容无法解析');
      }
    } else {
      failures.push(`接口 HTTP ${res.status}`);
    }
  } catch (error) {
    failures.push(`接口 ${errorText(error)}`);
  }

  // 3) 发布页兜底：跟随 /releases/latest 跳转取版本号。
  if (!latestTag) {
    try {
      const res = await fetchText(`${RELEASES_URL}/latest`);
      if (res.status === 404) {
        sawNoRelease = true;
      } else if (res.ok) {
        const match = /\/tag\/([^/?#]+)/.exec(res.url || '');
        if (match) {
          const tag = decodeURIComponent(match[1]);
          latestTag = normalizeVersion(tag);
          latestUrl = `${REPO_URL}/releases/tag/${match[1]}`;
        } else {
          failures.push('发布页未返回版本号');
        }
      } else {
        failures.push(`发布页 HTTP ${res.status}`);
      }
    } catch (error) {
      failures.push(`发布页 ${errorText(error)}`);
    }
  }

  if (latestTag) {
    const available = compareVersions(latestTag, current) > 0;
    return {
      ok: true,
      state: available ? 'available' : 'latest',
      current,
      latest: latestTag,
      notes,
      url: latestUrl || `${REPO_URL}/releases/tag/v${latestTag}`,
      publishedAt
    };
  }

  // 只有权威来源明确表示“没有发布”时才报 no-release，其余一律如实报错。
  if (sawNoRelease) {
    return { ok: true, state: 'no-release', current, url: RELEASES_URL };
  }

  return {
    ok: false,
    state: 'error',
    current,
    message: '网络或 GitHub 接口暂时不可用，没能读到发布版本信息。请检查网络后重试，也可以点“在浏览器打开”手动查看。',
    detail: failures.join('；') || '没有可用的更新来源'
  };
}

/* ---------- IPC ---------- */

ipcMain.handle('win:action', (_event, action) => {
  if (action === 'minimize') {
    if (mainWin) mainWin.minimize();
    return;
  }
  if (action === 'quit') {
    app.quit();
    return;
  }
  const win = BrowserWindow.fromWebContents(_event.sender) || mainWin;
  if (!win || win.isDestroyed()) return;
  const wc = win.webContents;

  switch (action) {
    case 'undo': wc.undo(); break;
    case 'redo': wc.redo(); break;
    case 'cut': wc.cut(); break;
    case 'copy': wc.copy(); break;
    case 'paste': wc.paste(); break;
    case 'selectAll': wc.selectAll(); break;
    case 'reload': wc.reload(); break;
    case 'devtools': wc.toggleDevTools(); break;
    case 'zoomReset': wc.setZoomLevel(0); break;
    case 'zoomIn': wc.setZoomLevel(Math.min(wc.getZoomLevel() + 0.5, 5)); break;
    case 'zoomOut': wc.setZoomLevel(Math.max(wc.getZoomLevel() - 0.5, -3)); break;
    case 'fullscreen': win.setFullScreen(!win.isFullScreen()); break;
    case 'maximize':
      if (win.isMaximized()) win.unmaximize();
      else win.maximize();
      break;
    case 'close': win.close(); break;
    default: break;
  }
});

ipcMain.handle('win:state', event => {
  const win = BrowserWindow.fromWebContents(event.sender);
  return {
    maximized: !!win && win.isMaximized(),
    fullscreen: !!win && win.isFullScreen()
  };
});

ipcMain.handle('app:version', () => app.getVersion());

ipcMain.handle('app:info', () => ({
  version: app.getVersion(),
  repo: REPO_URL,
  releases: RELEASES_URL,
  packaged: app.isPackaged
}));

ipcMain.handle('clipboard:write', (_event, text) => {
  clipboard.writeText(String(text || ''));
  return true;
});

ipcMain.on('settings:sync', event => {
  event.returnValue = settings;
});

ipcMain.handle('settings:get', () => settings);

ipcMain.handle('settings:set', (_event, patch) => {
  if (!patch || typeof patch !== 'object') return settings;
  if (typeof patch.autoLaunch === 'boolean') setAutoLaunch(patch.autoLaunch);
  writeSettingsFile(patch);
  applySettings();
  sendOverlayStatus();
  return settings;
});

ipcMain.handle('settings:reset', () => {
  writeSettingsFile(Object.assign({}, DEFAULT_SETTINGS, { seenGuide: true }));
  applySettings();
  return settings;
});

ipcMain.handle('overlay:toggle', () => {
  toggleOverlay();
  return settings.overlayOn;
});

ipcMain.handle('overlay:preview', () => {
  previewUntil = Date.now() + 5000;
  refreshOverlay();
  return true;
});

ipcMain.handle('overlay:status', () => {
  const visible = !!(overlayWin && !overlayWin.isDestroyed() && overlayWin.isVisible());
  return {
    on: !!settings.overlayOn,
    visible,
    preview: Date.now() < previewUntil,
    autoFullscreen: !!settings.autoFullscreen,
    probe: !!fullscreenProbe
  };
});

ipcMain.handle('update:check', async () => fetchGithubRelease());

ipcMain.handle('update:open', () => {
  shell.openExternal(RELEASES_URL);
  return true;
});

ipcMain.handle('repo:open', () => {
  shell.openExternal(REPO_URL);
  return true;
});

/* ---------- 启动 ---------- */

const gotLock = app.requestSingleInstanceLock();
if (!gotLock) {
  app.quit();
} else {
  app.on('second-instance', () => showMain());

  app.whenReady().then(() => {
    Menu.setApplicationMenu(null);

    if (configuredCacheDir) {
      try {
        const codeCacheDir = path.join(configuredCacheDir, 'Code Cache');
        fs.mkdirSync(codeCacheDir, { recursive: true });
        session.defaultSession.setCodeCachePath(codeCacheDir);
      } catch (error) {
        console.warn('无法设置代码缓存目录：', error.message);
      }
    }

    initFullscreenProbe();
    createMainWindow(false);
    createOverlay();

    if (!settings.seenGuide) {
      previewUntil = Date.now() + 5000;
      writeSettingsFile({ seenGuide: true });
    }

    refreshOverlay();
    setInterval(refreshOverlay, 1200);

    try {
      globalShortcutRegister();
    } catch (error) {
      console.warn('热键注册失败：', error.message);
    }

    screen.on('display-metrics-changed', () => refreshOverlay());
    screen.on('display-added', () => refreshOverlay());
    screen.on('display-removed', () => refreshOverlay());

    // 启动后静默检查一次更新，有新版本时在界面顶部提示。
    if (app.isPackaged) {
      setTimeout(async () => {
        const result = await fetchGithubRelease();
        if (result && result.ok && result.state === 'available') {
          broadcast('update:hint', result);
        }
      }, 6000);
    }

    app.on('activate', () => {
      if (BrowserWindow.getAllWindows().length === 0) createMainWindow(false);
      else showMain();
    });
  });
}

function globalShortcutRegister() {
  globalShortcut.unregisterAll();
  globalShortcut.register('Control+Alt+M', () => toggleOverlay());
  globalShortcut.register('Control+Alt+S', () => showMain());
}

app.on('will-quit', () => {
  globalShortcut.unregisterAll();
});

app.on('window-all-closed', () => {
  app.quit();
});
