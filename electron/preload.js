const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('appBridge', {
  action(name) {
    return ipcRenderer.invoke('win:action', name);
  },
  getVersion() {
    return ipcRenderer.invoke('app:version');
  },
  getAppInfo() {
    return ipcRenderer.invoke('app:info');
  },
  getWindowState() {
    return ipcRenderer.invoke('win:state');
  },
  onWindowState(callback) {
    ipcRenderer.on('win:state', (_event, payload) => callback(payload));
  },
  copyText(text) {
    return ipcRenderer.invoke('clipboard:write', text);
  },
  initialSettings: (() => {
    try {
      return ipcRenderer.sendSync('settings:sync');
    } catch (error) {
      return {};
    }
  })(),
  getSettings() {
    return ipcRenderer.invoke('settings:get');
  },
  setSettings(patch) {
    return ipcRenderer.invoke('settings:set', patch);
  },
  resetSettings() {
    return ipcRenderer.invoke('settings:reset');
  },
  onSettingsChange(callback) {
    ipcRenderer.on('settings:changed', (_event, payload) => callback(payload));
  },
  toggleOverlay() {
    return ipcRenderer.invoke('overlay:toggle');
  },
  previewOverlay() {
    return ipcRenderer.invoke('overlay:preview');
  },
  getOverlayStatus() {
    return ipcRenderer.invoke('overlay:status');
  },
  onOverlayStatus(callback) {
    ipcRenderer.on('overlay:status', (_event, payload) => callback(payload));
  },
  checkUpdate() {
    return ipcRenderer.invoke('update:check');
  },
  openReleases() {
    return ipcRenderer.invoke('update:open');
  },
  openRepo() {
    return ipcRenderer.invoke('repo:open');
  },
  onUpdateHint(callback) {
    ipcRenderer.on('update:hint', (_event, payload) => callback(payload));
  }
});
