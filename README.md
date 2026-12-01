# 静视 · 3D 防晕辅助

给 3D 游戏加一层柔和的画面遮罩，减轻晕动感。纯本地运行，不修改游戏文件，也不读取游戏数据。

技术栈与「个人工作台」保持一致：Electron + 原生 HTML/CSS/JS（无框架、无打包器），electron-builder 生成 NSIS 安装包。

## 功能

- **画面遮罩**：暗角强度、两侧收窄，覆盖层点击穿透，不影响操作
- **准星**：圆点 / 十字，大小与不透明度可调
- **水平参考线**：位置与不透明度可调
- **暖色柔化**：降低蓝光刺激
- **呼吸引导**：4 / 5 / 6 次每分钟，右下角圆环跟随节奏
- **休息提醒**：10 / 15 / 20 / 30 分钟，到点画面顶部提示
- **自动显示**：默认常驻显示（桌面也可见）；可开启“只在前台全屏应用显示”
- **场景预设**：射击 / 竞速 / 开放世界
- **症状建议**：按游戏类型和不适症状给出可执行建议，并一键套用参数
- **三种主题**：日间 / 暮色 / 暗夜，设置自动保存

## 快捷键

| 快捷键 | 作用 |
| --- | --- |
| `Ctrl + Alt + M` | 开关遮罩 |
| `Ctrl + Alt + S` | 唤回主窗口 |

## 开发

```bash
npm install
npm start
```

## 打包

```bash
npm run dist:win
```

安装包输出到 `release/`，NSIS 向导中可选择安装目录、缓存目录与设置数据目录。

## 发布到 GitHub Release

仓库内置 `.github/workflows/build.yml`，做法与个人工作台一致：由 GitHub Actions 在云端打包并发布，不使用本地凭据。

1. 打标签并推送：

```bash
git tag v1.1.1
git push origin v1.1.1
```

2. Actions 在 `windows-latest` 上执行 `npm ci` 和 `npx electron-builder --win --publish never`
3. 构建完成后由 `softprops/action-gh-release` 自动创建 Release，附上安装包与 blockmap

也可以在仓库 Actions 页面手动运行 `build` 工作流。

## 检查更新

「帮助 → 检查更新」会通过 GitHub Releases 读取最新版本：

- 仓库：https://github.com/FDSGS/diannaofangyun3D
- 有新版本时顶部会出现提示，可直接打开下载页
- 尚无 Release 时会明确提示「还没有发布版本」，不会误报为网络错误

## 作者

李德胜 · 方城县破默网络科技工作室

- 微信：18625698675
- 邮箱：1316737309@qq.com

所有设置只保存在本机，不会上传到任何服务器。
