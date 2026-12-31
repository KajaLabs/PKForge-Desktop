; The Windows installer, for this user only (no administrator): makensis -DVERSION=… -DSOURCE=… -DOUT=… pkforge.nsi
Unicode true
SetCompressor /SOLID lzma
!include MUI2.nsh
Name "PKForge"
OutFile "${OUT}"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\PKForge"
InstallDirRegKey HKCU "Software\PKForge" "Folder"
!define UNINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\PKForge"
!define MUI_ICON "..\pkforge.ico"
!define MUI_UNICON "..\pkforge.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\app\PKForge.exe"
!include FileFunc.nsh
!include LogicLib.nsh
Var Update
Var Options
!define MUI_PAGE_CUSTOMFUNCTION_PRE NotInUpdate
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_PAGE_CUSTOMFUNCTION_PRE NotInUpdate
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

; /UPDATE: PKForge itself started this and is closing. It asks nothing, and opens PKForge again.
Function .onInit
  ${GetParameters} $0
  ClearErrors
  ${GetOptions} $0 "/UPDATE" $Update
  ${If} ${Errors}
    StrCpy $Update 0
  ${Else}
    StrCpy $Update 1
    SetAutoClose true
    ; Opened with --software, it opens so again.
    ClearErrors
    ${GetOptions} $0 "/SOFTWARE" $Options
    IfErrors +2
    StrCpy $Options "--software"
  ${EndIf}
FunctionEnd
Function NotInUpdate
  ${If} $Update == 1
    Abort
  ${EndIf}
FunctionEnd
Function WaitClosed
  StrCpy $1 0
  ${While} $1 < 60
    IfFileExists "$INSTDIR\app\PKForge.exe" 0 gone
    ClearErrors
    FileOpen $0 "$INSTDIR\app\PKForge.exe" a
    IfErrors 0 free
    Sleep 500
    IntOp $1 $1 + 1
  ${EndWhile}
  Goto gone
  free:
  FileClose $0
  gone:
FunctionEnd

; Windows doesn't let a running program's file be opened for writing.
!macro Closed un
Function ${un}Closed
  again:
  IfFileExists "$INSTDIR\app\PKForge.exe" 0 done
  ClearErrors
  FileOpen $0 "$INSTDIR\app\PKForge.exe" a
  IfErrors 0 free
  MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Close PKForge first, then try again." /SD IDCANCEL IDRETRY again
  Abort
  free:
  FileClose $0
  done:
FunctionEnd
!macroend
!insertmacro Closed ""
!insertmacro Closed "un."

Section
  ${If} $Update == 1
    DetailPrint "Waiting for PKForge to close..."
    Call WaitClosed
  ${EndIf}
  Call Closed
  ; Only the program is in "app": saves, the Bank and settings are elsewhere and are never touched.
  ; Unless the player made it portable: then that folder is set aside, and an update puts it back.
  IfFileExists "$INSTDIR\app\PKForge-data\*.*" 0 +5
  ClearErrors
  Rename "$INSTDIR\app\PKForge-data" "$INSTDIR\PKForge-data"
  IfErrors 0 +2
  Abort "PKForge-data could not be set aside. Nothing was changed."
  RMDir /r "$INSTDIR\app"
  SetOutPath "$INSTDIR\app"
  File /r "${SOURCE}\*"
  SetOutPath "$INSTDIR"
  IfFileExists "$INSTDIR\PKForge-data\*.*" 0 +2
  Rename "$INSTDIR\PKForge-data" "$INSTDIR\app\PKForge-data"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  SetOutPath "$INSTDIR\app"
  CreateShortcut "$SMPROGRAMS\PKForge.lnk" "$INSTDIR\app\PKForge.exe"
  WriteRegStr HKCU "Software\PKForge" "Folder" "$INSTDIR"
  WriteRegStr HKCU "${UNINST}" "DisplayName" "PKForge"
  WriteRegStr HKCU "${UNINST}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST}" "DisplayIcon" "$INSTDIR\app\PKForge.exe"
  WriteRegStr HKCU "${UNINST}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNINST}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST}" "NoRepair" 1
  ${If} $Update == 1
    Exec '"$INSTDIR\app\PKForge.exe" $Options'
  ${EndIf}
SectionEnd

Section "Uninstall"
  Call un.Closed
  ; Unless the player made it portable: then that folder is set aside, and an update puts it back.
  IfFileExists "$INSTDIR\app\PKForge-data\*.*" 0 +5
  ClearErrors
  Rename "$INSTDIR\app\PKForge-data" "$INSTDIR\PKForge-data"
  IfErrors 0 +2
  Abort "PKForge-data could not be set aside. Nothing was changed."
  RMDir /r "$INSTDIR\app"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\PKForge.lnk"
  DeleteRegKey HKCU "${UNINST}"
  DeleteRegKey HKCU "Software\PKForge"
SectionEnd
