!include LogicLib.nsh
!include nsDialogs.nsh
!include WinMessages.nsh
!include FileFunc.nsh

!ifndef BUILD_UNINSTALLER
  Var csDialog
  Var csCacheText
  Var csCacheBrowse
  Var csDataText
  Var csDataBrowse
  Var csDesktopCheckbox
  Var csCacheDir
  Var csDataDir
  Var csDefaultDrive
  Var csSystemDrive
  Var csOnlySystemDrive
  Var csExistingInstallDir
  Var csExplicitInstallDir
  Var csWantDesktopShortcut
  Var csPathValue
  Var csPathExpected
  Var csPathParent
  Var csPathLeaf
  Var csPathLength
  Var csPathIndex
  Var csPathChar
  Var csCandidate
  Var csCandidateLength
  Var csInstallLength
  Var csPathPrefix
  Var csShortcutIcon
!endif

!macro customPageAfterChangeDir
  !ifndef BUILD_UNINSTALLER
    Page custom CalmSightPathsCreate CalmSightPathsLeave
  !endif
!macroend

!macro customInstallMode
  !ifndef BUILD_UNINSTALLER
    !insertmacro setInstallModePerUser
    ${If} $csExistingInstallDir == ""
    ${AndIf} $csExplicitInstallDir == ""
      StrCpy $INSTDIR "$csDefaultDrive\${APP_FILENAME}"
    ${EndIf}
    Abort
  !endif
!macroend

!macro customInit
  ReadRegStr $csExistingInstallDir HKCU "${INSTALL_REGISTRY_KEY}" "InstallLocation"
  ReadRegStr $csCacheDir HKCU "${INSTALL_REGISTRY_KEY}" "CacheDir"
  ReadRegStr $csDataDir HKCU "${INSTALL_REGISTRY_KEY}" "DataDir"
  ReadRegStr $csWantDesktopShortcut HKCU "${INSTALL_REGISTRY_KEY}" "DesktopShortcut"
  ${StdUtils.GetParameter} $csExplicitInstallDir "D" ""

  Call CalmSightSelectDefaultDrive
  ${If} $csOnlySystemDrive == "1"
  ${AndIf} $csExistingInstallDir == ""
    ${IfNot} ${Silent}
      MessageBox MB_ICONEXCLAMATION|MB_OK "未检测到非系统盘。你可以继续手动选择安装、缓存和数据目录；如选择 C 盘，安装程序仍会自动添加应用专属目录。"
    ${EndIf}
  ${EndIf}

  ${If} $csCacheDir == ""
    StrCpy $csCacheDir "$csDefaultDrive\CalmSightCache"
  ${EndIf}
  ${If} $csDataDir == ""
    StrCpy $csDataDir "$csDefaultDrive\CalmSightData"
  ${EndIf}
  ${If} $csWantDesktopShortcut != "0"
    StrCpy $csWantDesktopShortcut "1"
  ${EndIf}
!macroend

!macro customInstall
  CreateDirectory "$csCacheDir"
  CreateDirectory "$csDataDir"

  WriteINIStr "$INSTDIR\storage.ini" "Storage" "CacheDir" "$csCacheDir"
  WriteINIStr "$INSTDIR\storage.ini" "Storage" "DataDir" "$csDataDir"
  WriteRegStr SHELL_CONTEXT "${INSTALL_REGISTRY_KEY}" "CacheDir" "$csCacheDir"
  WriteRegStr SHELL_CONTEXT "${INSTALL_REGISTRY_KEY}" "DataDir" "$csDataDir"
  WriteRegStr SHELL_CONTEXT "${INSTALL_REGISTRY_KEY}" "DesktopShortcut" "$csWantDesktopShortcut"

  ${If} $csWantDesktopShortcut == "1"
    StrCpy $csShortcutIcon "$appExe"
    ${If} ${FileExists} "$INSTDIR\resources\icon.ico"
      StrCpy $csShortcutIcon "$INSTDIR\resources\icon.ico"
    ${EndIf}
    CreateShortCut "$newDesktopLink" "$appExe" "" "$csShortcutIcon" 0 "" "" "${APP_DESCRIPTION}"
    ClearErrors
    WinShell::SetLnkAUMI "$newDesktopLink" "${APP_ID}"
  ${Else}
    WinShell::UninstShortcut "$newDesktopLink"
    Delete "$newDesktopLink"
  ${EndIf}
  System::Call 'shell32::SHChangeNotify(i 0x8000000, i 0, i 0, i 0)'
  ; 覆盖安装时资源管理器可能仍显示旧图标，主动重建一次图标缓存。
  nsExec::ExecToLog '"$SYSDIR\ie4uinit.exe" -show'
!macroend

!macro customUnInstall
  ${IfNot} ${isKeepShortcuts}
    WinShell::UninstShortcut "$newDesktopLink"
    Delete "$newDesktopLink"
    ${If} $oldDesktopLink != $newDesktopLink
      WinShell::UninstShortcut "$oldDesktopLink"
      Delete "$oldDesktopLink"
    ${EndIf}
  ${EndIf}
!macroend

!macro customHeader
  !ifndef BUILD_UNINSTALLER
    Function CalmSightDriveCallback
      ${If} $csDefaultDrive == ""
        StrCpy $0 $9 2
        ${If} $0 != $csSystemDrive
          StrCpy $csDefaultDrive $0
          Push "StopGetDrives"
          Return
        ${EndIf}
      ${EndIf}
      Push ""
    FunctionEnd

    Function CalmSightSelectDefaultDrive
      StrCpy $csDefaultDrive ""
      StrCpy $csOnlySystemDrive "0"
      ReadEnvStr $csSystemDrive "SystemDrive"
      ${If} $csSystemDrive == ""
        StrCpy $csSystemDrive "C:"
      ${EndIf}

      ${GetDrives} "HDD" CalmSightDriveCallback
      ${If} $csDefaultDrive == ""
        StrCpy $csDefaultDrive $csSystemDrive
        StrCpy $csOnlySystemDrive "1"
      ${EndIf}
    FunctionEnd

    ; 输入：$R0 为父目录或完整目录，$R1 为末级目录名；输出：$R0。
    Function CalmSightNormalizePath
      StrCpy $csPathValue $R0
      StrCpy $csPathExpected $R1

      cs_trim_trailing:
        StrLen $csPathLength $csPathValue
        IntCmp $csPathLength 3 cs_trim_done cs_trim_done
        StrCpy $csPathChar $csPathValue 1 -1
        ${If} $csPathChar == "\"
        ${OrIf} $csPathChar == "/"
          StrCpy $csPathValue $csPathValue -1
          Goto cs_trim_trailing
        ${EndIf}
      cs_trim_done:

      StrLen $csPathLength $csPathValue
      ${If} $csPathLength == 2
        StrCpy $csPathChar $csPathValue 1 1
        ${If} $csPathChar == ":"
          StrCpy $R0 "$csPathValue\$csPathExpected"
          Return
        ${EndIf}
      ${ElseIf} $csPathLength == 3
        StrCpy $csPathChar $csPathValue 1 1
        ${If} $csPathChar == ":"
          StrCpy $csPathValue $csPathValue 2
          StrCpy $R0 "$csPathValue\$csPathExpected"
          Return
        ${EndIf}
      ${EndIf}

      StrCpy $csPathParent ""
      StrCpy $csPathLeaf $csPathValue
      StrLen $csPathLength $csPathValue
      IntOp $csPathIndex $csPathLength - 1

      cs_find_leaf:
        IntCmp $csPathIndex 0 cs_compare_leaf cs_compare_leaf
        StrCpy $csPathChar $csPathValue 1 $csPathIndex
        ${If} $csPathChar == "\"
        ${OrIf} $csPathChar == "/"
          IntOp $csPathLength $csPathIndex + 1
          StrCpy $csPathLeaf $csPathValue "" $csPathLength
          StrCpy $csPathParent $csPathValue $csPathIndex
          Goto cs_compare_leaf
        ${EndIf}
        IntOp $csPathIndex $csPathIndex - 1
        Goto cs_find_leaf

      cs_compare_leaf:
        System::Call 'kernel32::lstrcmpiW(w "$csPathLeaf", w "$csPathExpected")i.r0'
        ${If} $0 == 0
          ${If} $csPathParent == ""
            StrCpy $R0 $csPathExpected
          ${Else}
            StrCpy $R0 "$csPathParent\$csPathExpected"
          ${EndIf}
        ${Else}
          StrCpy $R0 "$csPathValue\$csPathExpected"
        ${EndIf}
    FunctionEnd

    ; 输入：$R0 为候选目录；输出：$R0=1 表示候选目录等于或位于安装目录内。
    Function CalmSightIsWithinInstall
      StrCpy $csCandidate $R0
      StrLen $csCandidateLength $csCandidate
      StrLen $csInstallLength $INSTDIR
      StrCpy $csPathPrefix $csCandidate $csInstallLength
      System::Call 'kernel32::lstrcmpiW(w "$csPathPrefix", w "$INSTDIR")i.r0'
      ${If} $0 != 0
        StrCpy $R0 "0"
        Return
      ${EndIf}
      ${If} $csCandidateLength == $csInstallLength
        StrCpy $R0 "1"
        Return
      ${EndIf}
      ${If} $csCandidateLength < $csInstallLength
        StrCpy $R0 "0"
        Return
      ${EndIf}
      StrCpy $csPathChar $csCandidate 1 $csInstallLength
      ${If} $csPathChar == "\"
        StrCpy $R0 "1"
      ${Else}
        StrCpy $R0 "0"
      ${EndIf}
    FunctionEnd

    Function CalmSightBrowseCache
      ${NSD_GetText} $csCacheText $0
      nsDialogs::SelectFolderDialog "选择缓存父目录，将自动添加 CalmSightCache" "$0"
      Pop $0
      ${If} $0 != "error"
        StrCpy $R0 $0
        StrCpy $R1 "CalmSightCache"
        Call CalmSightNormalizePath
        ${NSD_SetText} $csCacheText $R0
      ${EndIf}
    FunctionEnd

    Function CalmSightBrowseData
      ${NSD_GetText} $csDataText $0
      nsDialogs::SelectFolderDialog "选择数据存储父目录，将自动添加 CalmSightData" "$0"
      Pop $0
      ${If} $0 != "error"
        StrCpy $R0 $0
        StrCpy $R1 "CalmSightData"
        Call CalmSightNormalizePath
        ${NSD_SetText} $csDataText $R0
      ${EndIf}
    FunctionEnd

    Function CalmSightPathsCreate
      !insertmacro MUI_HEADER_TEXT "存储位置与快捷方式" "选择父目录后会自动添加应用专属目录。"
      StrCpy $R0 $INSTDIR
      StrCpy $R1 "${APP_FILENAME}"
      Call CalmSightNormalizePath
      StrCpy $INSTDIR $R0

      nsDialogs::Create 1018
      Pop $csDialog
      ${If} $csDialog == "error"
        Abort
      ${EndIf}

      ${NSD_CreateLabel} 0 0 100% 12u "安装目录（已自动添加应用目录）："
      Pop $0
      ${NSD_CreateLabel} 0 12u 100% 20u "$INSTDIR"
      Pop $0

      ${NSD_CreateLabel} 0 38u 100% 12u "缓存目录："
      Pop $0
      ${NSD_CreateText} 0 51u 78% 12u "$csCacheDir"
      Pop $csCacheText
      ${NSD_CreateButton} 81% 50u 19% 14u "浏览..."
      Pop $csCacheBrowse
      ${NSD_OnClick} $csCacheBrowse CalmSightBrowseCache

      ${NSD_CreateLabel} 0 72u 100% 12u "设置数据存储目录："
      Pop $0
      ${NSD_CreateText} 0 85u 78% 12u "$csDataDir"
      Pop $csDataText
      ${NSD_CreateButton} 81% 84u 19% 14u "浏览..."
      Pop $csDataBrowse
      ${NSD_OnClick} $csDataBrowse CalmSightBrowseData

      ${NSD_CreateCheckbox} 0 111u 100% 12u "在桌面创建“静视”快捷方式"
      Pop $csDesktopCheckbox
      SendMessage $csDesktopCheckbox ${BM_SETCHECK} $csWantDesktopShortcut 0
      nsDialogs::Show
    FunctionEnd

    Function CalmSightPathsLeave
      ${NSD_GetText} $csCacheText $csCacheDir
      ${NSD_GetText} $csDataText $csDataDir
      ${If} $csCacheDir == ""
      ${OrIf} $csDataDir == ""
        MessageBox MB_ICONEXCLAMATION|MB_OK "缓存目录和设置数据存储目录不能为空。"
        Abort
      ${EndIf}

      StrCpy $R0 $csCacheDir
      StrCpy $R1 "CalmSightCache"
      Call CalmSightNormalizePath
      StrCpy $csCacheDir $R0
      ${NSD_SetText} $csCacheText $csCacheDir

      StrCpy $R0 $csDataDir
      StrCpy $R1 "CalmSightData"
      Call CalmSightNormalizePath
      StrCpy $csDataDir $R0
      ${NSD_SetText} $csDataText $csDataDir

      System::Call 'kernel32::lstrcmpiW(w "$csCacheDir", w "$csDataDir")i.r0'
      ${If} $0 == 0
        MessageBox MB_ICONEXCLAMATION|MB_OK "缓存目录和设置数据存储目录不能相同，请分别选择。"
        Abort
      ${EndIf}

      StrCpy $R0 $csCacheDir
      Call CalmSightIsWithinInstall
      ${If} $R0 == "1"
        MessageBox MB_ICONEXCLAMATION|MB_OK "缓存目录不能放在安装目录内，否则卸载时会被一并删除。"
        Abort
      ${EndIf}
      StrCpy $R0 $csDataDir
      Call CalmSightIsWithinInstall
      ${If} $R0 == "1"
        MessageBox MB_ICONEXCLAMATION|MB_OK "设置数据存储目录不能放在安装目录内，否则卸载时会被一并删除。"
        Abort
      ${EndIf}

      SendMessage $csDesktopCheckbox ${BM_GETCHECK} 0 0 $csWantDesktopShortcut
    FunctionEnd
  !endif
!macroend
