# -*- coding: utf-8 -*-
Unicode true
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /SOLID zlib
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!include "..\..\build\Assets.nsh"

!define APPKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Pawstep"
Name "Pawstep 小爪步"
OutFile "..\..\dist\Pawstep-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Pawstep"
InstallDirRegKey HKCU "${APPKEY}" "InstallLocation"
BrandingText "Pawstep  ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1028 "ProductName" "Pawstep"
VIAddVersionKey /LANG=1028 "FileDescription" "Pawstep 小爪步安裝程式"
VIAddVersionKey /LANG=1028 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1028 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=1028 "LegalCopyright" "Copyright (c) 2026 nyanfox87"

!define MUI_ICON "..\..\build\Pawstep.ico"
!define MUI_UNICON "..\..\build\Pawstep.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "..\..\build\Wizard.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP_STRETCH FitControl
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "..\..\build\Wizard.bmp"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "歡迎安裝 Pawstep 小爪步"
!define MUI_WELCOMEPAGE_TEXT "讓狐狸娘或貓咪跟著滑鼠一起跑。$\r$\n$\r$\n這個版本只會安裝在目前的 Windows 帳戶，不會設定開機自動啟動。$\r$\n$\r$\n安裝後，可從開始功能表選擇圓點模式或保留原本的游標。"
!insertmacro MUI_PAGE_WELCOME
!define MUI_COMPONENTSPAGE_NODESC
!insertmacro MUI_PAGE_COMPONENTS
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE ValidateDirectory
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "Pawstep 已安裝完成"
!define MUI_FINISHPAGE_TEXT "從開始功能表啟動 Pawstep。在通知區域的貓臉圖示按右鍵，即可切換角色或結束程式。$\r$\n$\r$\n若免安裝版仍在執行，請先將它結束。"
!define MUI_FINISHPAGE_RUN "$INSTDIR\Pawstep.exe"
!define MUI_FINISHPAGE_RUN_TEXT "啟動 Pawstep 圓點模式"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH
!insertmacro MUI_LANGUAGE "TradChinese"

# On upgrades, never replace a running executable or interrupt cursor restoration.
!macro CheckInUse
    ${If} ${FileExists} "$INSTDIR\Pawstep.exe"
        ClearErrors
        FileOpen $0 "$INSTDIR\Pawstep.exe" a
        ${If} ${Errors}
            MessageBox MB_OK|MB_ICONEXCLAMATION "請先在通知區域結束 Pawstep，再試一次。" /SD IDOK
            SetErrorLevel 2
            Abort
        ${EndIf}
        FileClose $0
    ${EndIf}
!macroend

Function ValidateDirectory
    ReadRegStr $1 HKCU "${APPKEY}" "InstallLocation"
    ${If} $1 != ""
    ${AndIf} $1 != $INSTDIR
        MessageBox MB_OK|MB_ICONEXCLAMATION "若要更換安裝位置，請先解除安裝原本的 Pawstep。" /SD IDOK
        SetErrorLevel 2
        Abort
    ${EndIf}
    ${If} $1 != $INSTDIR
        # "*.*" alone also matches . and .. in an existing empty directory.
        ClearErrors
        FindFirst $R0 $R1 "$INSTDIR\*"
        IfErrors EmptyFolder
        NextEntry:
            StrCmp $R1 "" EndScan
            StrCmp $R1 "." SkipEntry
            StrCmp $R1 ".." SkipEntry
            FindClose $R0
            MessageBox MB_OK|MB_ICONEXCLAMATION "請選擇空白資料夾，避免覆寫現有檔案。" /SD IDOK
            SetErrorLevel 2
            Abort
        SkipEntry:
            FindNext $R0 $R1
            IfErrors EndScan NextEntry
        EndScan:
            FindClose $R0
        EmptyFolder:
            ClearErrors
    ${EndIf}
    !insertmacro CheckInUse
FunctionEnd

Section "Pawstep、游標與 3D 模型" Core
    SectionIn RO
    SetShellVarContext current
    Call ValidateDirectory
    SetErrorLevel 0
    SetOutPath "$INSTDIR"
    File /oname=Pawstep.exe "..\..\dist\Pawstep-Portable.exe"
    File "..\..\LICENSE"
    File "..\..\使用說明.txt"
    !insertmacro InstallAssets
    SetOutPath "$INSTDIR"
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    CreateDirectory "$SMPROGRAMS\Pawstep"
    CreateShortcut "$SMPROGRAMS\Pawstep\Pawstep.lnk" "$INSTDIR\Pawstep.exe"
    CreateShortcut "$SMPROGRAMS\Pawstep\Pawstep（保留原指標）.lnk" "$INSTDIR\Pawstep.exe" "--keep-cursor"
    CreateShortcut "$SMPROGRAMS\Pawstep\使用說明.lnk" "$INSTDIR\使用說明.txt"
    WriteRegStr HKCU "${APPKEY}" "DisplayName" "Pawstep 小爪步"
    WriteRegStr HKCU "${APPKEY}" "DisplayVersion" "${VERSION}"
    WriteRegStr HKCU "${APPKEY}" "DisplayIcon" '"$INSTDIR\Pawstep.exe",0'
    WriteRegStr HKCU "${APPKEY}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${APPKEY}" "Publisher" "nyanfox87"
    WriteRegStr HKCU "${APPKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKCU "${APPKEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
    WriteRegDWORD HKCU "${APPKEY}" "NoModify" 1
    WriteRegDWORD HKCU "${APPKEY}" "NoRepair" 1
    ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
    WriteRegDWORD HKCU "${APPKEY}" "EstimatedSize" $0
SectionEnd

Section /o "建立桌面捷徑（圓點模式）" Shortcut
    ${IfNot} ${FileExists} "$DESKTOP\Pawstep 小爪步.lnk"
        ClearErrors
        CreateShortcut "$DESKTOP\Pawstep 小爪步.lnk" "$INSTDIR\Pawstep.exe"
        ${IfNot} ${Errors}
            WriteRegDWORD HKCU "${APPKEY}" "DesktopShortcut" 1
        ${EndIf}
    ${EndIf}
SectionEnd

Section "Uninstall"
    SetShellVarContext current
    ReadRegStr $1 HKCU "${APPKEY}" "InstallLocation"
    ${If} $1 != $INSTDIR
        MessageBox MB_OK|MB_ICONEXCLAMATION "安裝位置不符，請從 Windows 的已安裝應用程式解除安裝。" /SD IDOK
        SetErrorLevel 2
        Abort
    ${EndIf}
    !insertmacro CheckInUse
    ReadRegDWORD $1 HKCU "${APPKEY}" "DesktopShortcut"
    ${If} $1 == 1
        Delete "$DESKTOP\Pawstep 小爪步.lnk"
    ${EndIf}
    Delete "$SMPROGRAMS\Pawstep\Pawstep.lnk"
    Delete "$SMPROGRAMS\Pawstep\Pawstep（保留原指標）.lnk"
    Delete "$SMPROGRAMS\Pawstep\使用說明.lnk"
    RMDir "$SMPROGRAMS\Pawstep"
    !insertmacro RemoveAssets
    Delete "$INSTDIR\使用說明.txt"
    Delete "$INSTDIR\LICENSE"
    Delete "$INSTDIR\Pawstep.exe"
    Delete "$INSTDIR\Uninstall.exe"
    DeleteRegKey HKCU "${APPKEY}"
    RMDir "$INSTDIR"
SectionEnd
