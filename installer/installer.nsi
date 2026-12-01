; 静视 CalmSight 安装程序（NSIS 3.x，参考「个人工作台」的 electron-builder NSIS 配置）
; 当前用户安装、可选安装目录、可勾选桌面快捷方式、完成页可直接运行。

Unicode true
ManifestDPIAware true

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"

!define APP_NAME      "静视"
!define APP_FULL      "静视 CalmSight"
!define APP_VER       "1.0.0"
!define APP_PUBLISHER "方城县破默网络科技工作室"
!define APP_URL       "https://github.com/FDSGS/diannaofangyun3D"
!define UNINST_KEY    "Software\Microsoft\Windows\CurrentVersion\Uninstall\CalmSight"

Name "${APP_FULL} ${APP_VER}"
OutFile "..\release\CalmSight-1.0.0-x64-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\CalmSight"
InstallDirRegKey HKCU "Software\CalmSight" "InstallDir"
RequestExecutionLevel user
SetCompressor /SOLID lzma

Function .onInit
  SetShellVarContext current
FunctionEnd

Function un.onInit
  SetShellVarContext current
FunctionEnd

Icon "..\assets\icon-light.ico"
UninstallIcon "..\assets\icon-light.ico"

VIProductVersion "1.0.0.0"
VIAddVersionKey "ProductName"     "${APP_FULL}"
VIAddVersionKey "FileDescription" "静视 · 3D 防晕辅助 安装程序"
VIAddVersionKey "FileVersion"     "${APP_VER}"
VIAddVersionKey "ProductVersion"  "${APP_VER}"
VIAddVersionKey "CompanyName"     "${APP_PUBLISHER}"
VIAddVersionKey "LegalCopyright"  "Copyright © 2026 李德胜 · ${APP_PUBLISHER}"

; ---------- 界面 ----------
!define MUI_ABORTWARNING
!define MUI_ICON   "..\assets\icon-light.ico"
!define MUI_UNICON "..\assets\icon-light.ico"

!define MUI_WELCOMEPAGE_TITLE "安装 静视 CalmSight"
!define MUI_WELCOMEPAGE_TEXT "静视是一个 3D 防晕辅助工具：在游戏画面上叠加一层可点击穿透的遮罩、准星与参考线，$\r$\n在桌面上看不出来，只有全屏游戏时才会出现。$\r$\n$\r$\n全程以当前用户身份安装，不需要管理员权限，也不会修改系统设置。"

!define MUI_DIRECTORYPAGE_TEXT_TOP "静视会安装到下面的文件夹。$\r$\n建议保持默认位置；如需换盘，可以点「浏览」选择其他目录。"
!define MUI_DIRECTORYPAGE_TEXT_DESTINATION "安装到："

!define MUI_FINISHPAGE_TITLE "静视 已安装完成"
!define MUI_FINISHPAGE_TEXT "双击「静视」即可打开设置窗口。$\r$\n$\r$\n用法：先开静视，再开游戏；把游戏画面设为「无边框窗口 / 窗口化全屏」，$\r$\n切到游戏后遮罩会自动出现。Ctrl + Alt + M 可随时开关遮罩。"
!define MUI_FINISHPAGE_RUN "$INSTDIR\启动 静视.cmd"
!define MUI_FINISHPAGE_RUN_TEXT "立即运行 静视"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\README.md"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "查看使用说明"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "SimpChinese"

; ---------- 组件 ----------
Section "静视 主程序（必需）" SEC_MAIN
  SectionIn RO

  SetOutPath "$INSTDIR"

  ; 系统开启了「智能应用控制」时，未签名 exe 会被拦截，因此默认用 PowerShell 启动器。
  ; 关闭该功能后可以直接运行 CalmSight.exe（体积小、启动快）。
  File "..\CalmSight.exe"
  File "..\启动 静视.cmd"
  File "..\launch.ps1"
  File "..\README.md"

  SetOutPath "$INSTDIR\assets"
  File "..\assets\icon-light.ico"
  File "..\assets\icon-dark.ico"

  SetOutPath "$INSTDIR\src"
  File "..\src\*.cs"

  SetOutPath "$INSTDIR"

  ; 写入卸载信息
  WriteRegStr HKCU "Software\CalmSight" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APP_FULL}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${APP_VER}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${UNINST_KEY}" "URLInfoAbout" "${APP_URL}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\CalmSight.exe"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\uninst.exe"'
  WriteRegStr HKCU "${UNINST_KEY}" "QuietUninstallString" '"$INSTDIR\uninst.exe" /S'
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1

  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  IntFmt $0 "0x%08X" $0
  WriteRegDWORD HKCU "${UNINST_KEY}" "EstimatedSize" "$0"

  WriteUninstaller "$INSTDIR\uninst.exe"

  ; 开始菜单
  CreateDirectory "$SMPROGRAMS\静视"
  Delete "$SMPROGRAMS\静视\静视.lnk"

  ; 智能应用控制开启时，快捷方式指向兼容启动器，否则直接指向 exe
  ReadRegDWORD $9 HKLM "SYSTEM\CurrentControlSet\Control\CI\Policy" "VerifiedAndReputablePolicyState"
  ${If} $9 == 1
    CreateShortCut "$SMPROGRAMS\静视\静视.lnk" "$INSTDIR\启动 静视.cmd" "" "$INSTDIR\CalmSight.exe" 0
  ${Else}
    CreateShortCut "$SMPROGRAMS\静视\静视.lnk" "$INSTDIR\CalmSight.exe" "" "$INSTDIR\CalmSight.exe" 0
  ${EndIf}

  CreateShortCut "$SMPROGRAMS\静视\卸载 静视.lnk" "$INSTDIR\uninst.exe"
SectionEnd

Section "创建桌面快捷方式" SEC_DESKTOP
  Delete "$DESKTOP\静视.lnk"
  ${If} $9 == 1
    CreateShortCut "$DESKTOP\静视.lnk" "$INSTDIR\启动 静视.cmd" "" "$INSTDIR\CalmSight.exe" 0
  ${Else}
    CreateShortCut "$DESKTOP\静视.lnk" "$INSTDIR\CalmSight.exe" "" "$INSTDIR\CalmSight.exe" 0
  ${EndIf}
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SEC_MAIN} "静视主程序与图标资源，必需。"
  !insertmacro MUI_DESCRIPTION_TEXT ${SEC_DESKTOP} "在桌面上放一个「静视」快捷方式。"
!insertmacro MUI_FUNCTION_DESCRIPTION_END

; ---------- 卸载 ----------
Section "Uninstall"
  Delete "$DESKTOP\静视.lnk"
  Delete "$SMPROGRAMS\静视\静视.lnk"
  Delete "$SMPROGRAMS\静视\卸载 静视.lnk"
  RMDir "$SMPROGRAMS\静视"

  Delete "$INSTDIR\CalmSight.exe"
  Delete "$INSTDIR\启动 静视.cmd"
  Delete "$INSTDIR\launch.ps1"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\assets\icon-light.ico"
  Delete "$INSTDIR\assets\icon-dark.ico"
  RMDir "$INSTDIR\assets"
  Delete "$INSTDIR\uninst.exe"
  Delete "$INSTDIR\src\*.cs"
  RMDir "$INSTDIR\src"
  RMDir "$INSTDIR"

  DeleteRegKey HKCU "${UNINST_KEY}"
  DeleteRegKey HKCU "Software\CalmSight"

  ; 设置文件保留在 %APPDATA%\CalmSight，重装后可继续使用
SectionEnd
