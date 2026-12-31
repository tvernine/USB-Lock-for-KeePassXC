; Per-user installer, no administrator rights needed.
; makensis -DVERSION=0.4.0 installer/installer.nsi
Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!ifndef VERSION
  !define VERSION "0.0.0"
!endif
!define ID "UsbLock"
!define NAME "USB Lock for KeePassXC"
!define RUN "Software\Microsoft\Windows\CurrentVersion\Run"
!define UNINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\${ID}"

; Versions 0.1 and 0.2 were in French and used another name.
!define OLD_ID "VerrouUSB"
!define OLD_DIR "$LOCALAPPDATA\Programs\${OLD_ID}"

Name "${NAME}"
OutFile "..\dist\UsbLock-Setup-${VERSION}.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\${ID}"
SetCompressor /SOLID lzma
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1033 "ProductName" "${NAME}"
VIAddVersionKey /LANG=1033 "FileDescription" "${NAME} Setup"
VIAddVersionKey /LANG=1033 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1033 "LegalCopyright" "MIT License"

!define MUI_ICON "..\src\UsbLock\app.ico"
!define MUI_UNICON "..\src\UsbLock\app.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\UsbLock.exe"
!define MUI_FINISHPAGE_RUN_TEXT "$(ChooseKey)"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
; The first language is the fallback.
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "French"

LangString LangCode ${LANG_ENGLISH} "en"
LangString LangCode ${LANG_FRENCH} "fr"
LangString ChooseKey ${LANG_ENGLISH} "Choose my USB key now"
LangString ChooseKey ${LANG_FRENCH} "Choisir ma clé USB maintenant"
LangString NeedDotNet ${LANG_ENGLISH} ".NET Framework 4.8 is required. It comes with Windows 11 and recent versions of Windows 10."
LangString NeedDotNet ${LANG_FRENCH} ".NET Framework 4.8 est nécessaire. Il est fourni avec Windows 11 et les versions récentes de Windows 10."

; Ask for the language on every install, so that running the installer again changes it.
!define MUI_LANGDLL_ALWAYSSHOW
!define MUI_LANGDLL_REGISTRY_ROOT HKCU
!define MUI_LANGDLL_REGISTRY_KEY "Software\${ID}"
!define MUI_LANGDLL_REGISTRY_VALUENAME "InstallerLanguage"
!insertmacro MUI_RESERVEFILE_LANGDLL

; An app that is closing can hold its file for a moment after "--quit" returns.
!macro DeleteWhenFree FILE
  ${For} $R0 1 40
    Delete "${FILE}"
    ${IfNot} ${FileExists} "${FILE}"
      ${Break}
    ${EndIf}
    Sleep 250
  ${Next}
!macroend

Function .onInit
  !insertmacro MUI_LANGDLL_DISPLAY
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_ICONSTOP "$(NeedDotNet)" /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Function un.onInit
  !insertmacro MUI_UNGETLANGUAGE
FunctionEnd

Section
  ; Update: close the running app before replacing the file.
  ${If} ${FileExists} "$INSTDIR\UsbLock.exe"
    ExecWait '"$INSTDIR\UsbLock.exe" --quit'
    !insertmacro DeleteWhenFree "$INSTDIR\UsbLock.exe"
  ${EndIf}
  SetOutPath "$INSTDIR"
  File "..\src\UsbLock\bin\Release\net48\UsbLock.exe"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${NAME}.lnk" "$INSTDIR\UsbLock.exe"
  WriteRegStr HKCU "Software\${ID}" "Language" "$(LangCode)"
  WriteRegStr HKCU "Software\${ID}" "InstallerLanguage" "$LANGUAGE"
  WriteRegStr HKCU "${UNINST}" "DisplayName" "${NAME}"
  WriteRegStr HKCU "${UNINST}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST}" "DisplayIcon" "$INSTDIR\UsbLock.exe"
  WriteRegStr HKCU "${UNINST}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINST}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINST}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST}" "NoRepair" 1

  ; Move the settings of the old French version, then remove it.
  ${If} ${FileExists} "${OLD_DIR}\Desinstaller.exe"
    ${If} ${FileExists} "$APPDATA\${OLD_ID}\reglages.json"
    ${AndIfNot} ${FileExists} "$APPDATA\${ID}\settings.json"
      CreateDirectory "$APPDATA\${ID}"
      CopyFiles /SILENT "$APPDATA\${OLD_ID}\reglages.json" "$APPDATA\${ID}\settings.json"
    ${EndIf}
    ReadRegStr $0 HKCU "${RUN}" "${OLD_ID}"
    ${If} $0 != ""
      WriteRegStr HKCU "${RUN}" "${ID}" '"$INSTDIR\UsbLock.exe" --background'
    ${EndIf}
    ; _?= makes the old uninstaller run in place, so that ExecWait really waits.
    ExecWait '"${OLD_DIR}\Desinstaller.exe" /S _?=${OLD_DIR}'
    !insertmacro DeleteWhenFree "${OLD_DIR}\VerrouUSB.exe"
    Delete "${OLD_DIR}\Desinstaller.exe"
    RMDir "${OLD_DIR}"
  ${EndIf}
SectionEnd

Section "Uninstall"
  ExecWait '"$INSTDIR\UsbLock.exe" --quit'
  DeleteRegValue HKCU "${RUN}" "${ID}"
  DeleteRegKey HKCU "${UNINST}"
  DeleteRegKey HKCU "Software\${ID}"
  Delete "$SMPROGRAMS\${NAME}.lnk"
  Delete "$APPDATA\${ID}\settings.json"
  RMDir "$APPDATA\${ID}"
  !insertmacro DeleteWhenFree "$INSTDIR\UsbLock.exe"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
