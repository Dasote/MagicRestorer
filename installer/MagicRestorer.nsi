Unicode True
SetCompressor zlib
CRCCheck force

!include "MUI2.nsh"
!include "nsDialogs.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"

!ifndef PUBLISH_DIR
  !error "PUBLISH_DIR must point to the prepared public publish directory."
!endif
!ifndef OUTPUT_DIR
  !define OUTPUT_DIR "..\artifacts\release\v0.4.4-alpha.3"
!endif

!define APP_NAME "Magic Restorer"
!define APP_VERSION "0.4.4-alpha.3"
!define APP_EXE "MagicRestorer.exe"
!define APP_PUBLISHER "Magic Restorer contributors"
!define APP_REG_KEY "Software\MagicRestorer"
!define APP_UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\MagicRestorer"

Name "${APP_NAME} α v0.4.4"
OutFile "${OUTPUT_DIR}\MagicRestorer-Setup-v${APP_VERSION}-win-x64.exe"
InstallDir "$LOCALAPPDATA\Programs\Magic Restorer"
InstallDirRegKey HKCU "${APP_REG_KEY}" "InstallDir"
RequestExecutionLevel user
ShowInstDetails show
ShowUninstDetails show
BrandingText "Magic Restorer / NSIS"
Icon "..\src\MagicRestorer.App\Assets\MagicRestorer.ico"
UninstallIcon "..\src\MagicRestorer.App\Assets\MagicRestorer.ico"

VIProductVersion "0.4.4.3"
VIAddVersionKey /LANG=1033 "ProductName" "Magic Restorer"
VIAddVersionKey /LANG=1033 "ProductVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=1033 "FileVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=1033 "CompanyName" "${APP_PUBLISHER}"
VIAddVersionKey /LANG=1033 "FileDescription" "Magic Restorer Setup"
VIAddVersionKey /LANG=1033 "LegalCopyright" "Copyright (c) 2026 Magic Restorer contributors"

Var WorkspaceRoot
Var WorkspaceInput
Var WorkspaceBrowseButton

!define MUI_ABORTWARNING
!define MUI_LANGDLL_REGISTRY_ROOT HKCU
!define MUI_LANGDLL_REGISTRY_KEY "${APP_REG_KEY}"
!define MUI_LANGDLL_REGISTRY_VALUENAME "InstallerUiLanguage"
!define MUI_LANGDLL_ALWAYSSHOW

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!define MUI_PAGE_CUSTOMFUNCTION_LEAVE VerifyInstallDirectory
!insertmacro MUI_PAGE_DIRECTORY
Page custom WorkspacePageCreate WorkspacePageLeave
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES

!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\ReadMe.txt"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "$(FinishReadMe)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "$(FinishRun)"
!define MUI_FINISHPAGE_RUN_NOTCHECKED
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_UNPAGE_FINISH

!insertmacro MUI_LANGUAGE "Japanese"
!insertmacro MUI_LANGUAGE "English"

LangString WorkspaceTitle ${LANG_JAPANESE} "一時保存先"
LangString WorkspaceTitle ${LANG_ENGLISH} "Temporary workspace"
LangString WorkspaceSubtitle ${LANG_JAPANESE} "中間PNG、ログ、中断ジョブの保存先を選択してください。"
LangString WorkspaceSubtitle ${LANG_ENGLISH} "Choose where intermediate PNGs, logs, and resumable jobs are stored."
LangString WorkspaceWarning ${LANG_JAPANESE} "処理中は大量のPNG読み書きが発生します。十分な空き容量のある専用フォルダを選択してください。HDDは書き込み寿命への不安を避けやすい一方、SSDより処理が遅くなる場合があります。完成動画や既存ファイルは削除しません。"
LangString WorkspaceWarning ${LANG_ENGLISH} "Processing performs intensive PNG reads and writes. Choose a dedicated folder with ample free space. An HDD may reduce concerns about SSD write wear, but can be slower. Existing files and completed videos are never removed."
LangString WorkspaceBrowse ${LANG_JAPANESE} "参照..."
LangString WorkspaceBrowse ${LANG_ENGLISH} "Browse..."
LangString WorkspaceBrowseTitle ${LANG_JAPANESE} "一時保存先を選択"
LangString WorkspaceBrowseTitle ${LANG_ENGLISH} "Select temporary workspace"
LangString WorkspaceEmpty ${LANG_JAPANESE} "一時保存先を指定してください。"
LangString WorkspaceEmpty ${LANG_ENGLISH} "Choose a temporary workspace."
LangString WorkspaceRootRejected ${LANG_JAPANESE} "ドライブ直下は指定できません。MagicRestorer-Tempなどの専用サブフォルダを選択してください。"
LangString WorkspaceRootRejected ${LANG_ENGLISH} "A drive root cannot be used. Choose a dedicated subfolder such as MagicRestorer-Temp."
LangString WorkspaceWriteFailed ${LANG_JAPANESE} "選択した一時保存先を作成または書き込みできません。別のフォルダを選択してください。"
LangString WorkspaceWriteFailed ${LANG_ENGLISH} "The selected workspace could not be created or written. Choose another folder."
LangString InstallDirectoryUnsafe ${LANG_JAPANESE} "指定したインストール先にはMagic Restorer以外のファイルがあります。誤削除防止のため、空のフォルダまたは既存のMagic Restorerフォルダを選択してください。"
LangString InstallDirectoryUnsafe ${LANG_ENGLISH} "The selected install directory contains files not managed by Magic Restorer. Choose an empty folder or an existing Magic Restorer installation."
LangString SectionCore ${LANG_JAPANESE} "Magic Restorer本体（必須）"
LangString SectionCore ${LANG_ENGLISH} "Magic Restorer application (required)"
LangString SectionDesktop ${LANG_JAPANESE} "デスクトップショートカット"
LangString SectionDesktop ${LANG_ENGLISH} "Desktop shortcut"
LangString SectionCoreDescription ${LANG_JAPANESE} "アプリ本体、Real-ESRGAN、RIFE、言語資源、ReadMe、ライセンス文をインストールします。FFmpegは権利上の理由で同梱しません。"
LangString SectionCoreDescription ${LANG_ENGLISH} "Installs the application, Real-ESRGAN, RIFE, language resources, ReadMe, and license notices. FFmpeg is not bundled for licensing reasons."
LangString SectionDesktopDescription ${LANG_JAPANESE} "デスクトップにMagic Restorerのショートカットを作成します。"
LangString SectionDesktopDescription ${LANG_ENGLISH} "Creates a Magic Restorer shortcut on the desktop."
LangString FinishReadMe ${LANG_JAPANESE} "ReadMeを開く"
LangString FinishReadMe ${LANG_ENGLISH} "Open ReadMe"
LangString FinishRun ${LANG_JAPANESE} "Magic Restorerを起動する"
LangString FinishRun ${LANG_ENGLISH} "Run Magic Restorer"
LangString UninstallMarkerMissing ${LANG_JAPANESE} "Magic Restorerの管理マーカーが見つからないため、安全のためインストールフォルダを削除しません。"
LangString UninstallMarkerMissing ${LANG_ENGLISH} "The Magic Restorer install marker was not found. The installation folder will not be removed for safety."

Function .onInit
  !insertmacro MUI_LANGDLL_DISPLAY

  ReadRegStr $0 HKCU "${APP_REG_KEY}" "InstallerWorkspaceRoot"
  StrCmp $0 "" 0 workspace_ready
  IfFileExists "D:\*.*" 0 no_d_drive
    StrCpy $0 "D:\MagicRestorer-Temp"
    Goto workspace_ready
  no_d_drive:
    StrCpy $0 "$LOCALAPPDATA\MagicRestorer\Jobs"
  workspace_ready:
  StrCpy $WorkspaceRoot $0
FunctionEnd

Function VerifyInstallDirectory
  IfFileExists "$INSTDIR\*.*" 0 install_directory_ok
  IfFileExists "$INSTDIR\.magicrestorer-install-marker" install_directory_ok
  MessageBox MB_ICONEXCLAMATION|MB_OK "$(InstallDirectoryUnsafe)"
  Abort
  install_directory_ok:
FunctionEnd

Function WorkspacePageCreate
  !insertmacro MUI_HEADER_TEXT "$(WorkspaceTitle)" "$(WorkspaceSubtitle)"
  nsDialogs::Create 1018
  Pop $0
  ${If} $0 == error
    Abort
  ${EndIf}

  ${NSD_CreateLabel} 0 0 100% 42u "$(WorkspaceWarning)"
  Pop $0
  ${NSD_CreateText} 0 50u 76% 13u "$WorkspaceRoot"
  Pop $WorkspaceInput
  ${NSD_CreateBrowseButton} 78% 50u 22% 13u "$(WorkspaceBrowse)"
  Pop $WorkspaceBrowseButton
  ${NSD_OnClick} $WorkspaceBrowseButton WorkspaceBrowseClick
  nsDialogs::Show
FunctionEnd

Function WorkspaceBrowseClick
  nsDialogs::SelectFolderDialog "$(WorkspaceBrowseTitle)" "$WorkspaceRoot"
  Pop $0
  StrCmp $0 error browse_done
  StrCmp $0 "" browse_done
  StrCpy $WorkspaceRoot $0
  ${NSD_SetText} $WorkspaceInput "$WorkspaceRoot"
  browse_done:
FunctionEnd

Function WorkspacePageLeave
  ${NSD_GetText} $WorkspaceInput $WorkspaceRoot
  StrCmp $WorkspaceRoot "" 0 workspace_not_empty
    MessageBox MB_ICONEXCLAMATION|MB_OK "$(WorkspaceEmpty)"
    Abort

  workspace_not_empty:
  GetFullPathName $WorkspaceRoot "$WorkspaceRoot"
  ${GetRoot} "$WorkspaceRoot" $0
  StrCmp $WorkspaceRoot $0 0 workspace_not_root
    MessageBox MB_ICONEXCLAMATION|MB_OK "$(WorkspaceRootRejected)"
    Abort

  workspace_not_root:
  ClearErrors
  CreateDirectory "$WorkspaceRoot"
  IfErrors workspace_write_failed
  FileOpen $0 "$WorkspaceRoot\.magic-restorer-write-test.tmp" w
  IfErrors workspace_write_failed
  FileWrite $0 "Magic Restorer write test"
  FileClose $0
  Delete "$WorkspaceRoot\.magic-restorer-write-test.tmp"
  Return

  workspace_write_failed:
  MessageBox MB_ICONEXCLAMATION|MB_OK "$(WorkspaceWriteFailed)"
  Abort
FunctionEnd

Section "$(SectionCore)" SecCore
  SectionIn RO
  SetOutPath "$INSTDIR"
  File /r "${PUBLISH_DIR}\*.*"
  File /oname=ReadMe.txt "assets\ReadMe.txt"

  FileOpen $0 "$INSTDIR\.magicrestorer-install-marker" w
  FileWrite $0 "${APP_VERSION}"
  FileClose $0

  CreateDirectory "$LOCALAPPDATA\MagicRestorer"
  WriteRegStr HKCU "${APP_REG_KEY}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${APP_REG_KEY}" "InstallerWorkspaceRoot" "$WorkspaceRoot"
  StrCmp $LANGUAGE 1041 0 installer_language_english
    WriteRegStr HKCU "${APP_REG_KEY}" "InstallerLanguage" "ja-JP"
    Goto installer_language_done
  installer_language_english:
    WriteRegStr HKCU "${APP_REG_KEY}" "InstallerLanguage" "en-US"
  installer_language_done:

  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\Magic Restorer"
  CreateShortcut "$SMPROGRAMS\Magic Restorer\Magic Restorer.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
  CreateShortcut "$SMPROGRAMS\Magic Restorer\ReadMe.lnk" "$INSTDIR\ReadMe.txt"
  CreateShortcut "$SMPROGRAMS\Magic Restorer\FFmpeg Setup Guide.lnk" "$INSTDIR\FFMPEG_SETUP.txt"
  CreateShortcut "$SMPROGRAMS\Magic Restorer\Uninstall Magic Restorer.lnk" "$INSTDIR\Uninstall.exe"

  WriteRegStr HKCU "${APP_UNINSTALL_KEY}" "DisplayName" "Magic Restorer α v0.4.4"
  WriteRegStr HKCU "${APP_UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${APP_UNINSTALL_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKCU "${APP_UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${APP_UNINSTALL_KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "${APP_UNINSTALL_KEY}" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
  WriteRegDWORD HKCU "${APP_UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${APP_UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

Section "$(SectionDesktop)" SecDesktop
  CreateShortcut "$DESKTOP\Magic Restorer.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
SectionEnd

!insertmacro MUI_FUNCTION_DESCRIPTION_BEGIN
  !insertmacro MUI_DESCRIPTION_TEXT ${SecCore} "$(SectionCoreDescription)"
  !insertmacro MUI_DESCRIPTION_TEXT ${SecDesktop} "$(SectionDesktopDescription)"
!insertmacro MUI_FUNCTION_DESCRIPTION_END

Section "Uninstall"
  IfFileExists "$INSTDIR\.magicrestorer-install-marker" uninstall_managed
    MessageBox MB_ICONSTOP|MB_OK "$(UninstallMarkerMissing)"
    Abort

  uninstall_managed:
  Delete "$DESKTOP\Magic Restorer.lnk"
  RMDir /r "$SMPROGRAMS\Magic Restorer"
  DeleteRegKey HKCU "${APP_UNINSTALL_KEY}"
  DeleteRegValue HKCU "${APP_REG_KEY}" "InstallDir"
  RMDir /r "$INSTDIR"
SectionEnd

!insertmacro MUI_RESERVEFILE_LANGDLL
