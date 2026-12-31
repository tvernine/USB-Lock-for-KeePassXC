; Installateur pour l'utilisateur courant, sans droits administrateur.
; makensis -DVERSION=0.2.0 installer/installateur.nsi
Unicode true
!include "MUI2.nsh"
!ifndef VERSION
  !define VERSION "0.0.0"
!endif
!define ID "VerrouUSB"
!define NOM "Verrou USB pour KeePassXC"
!define UNINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\${ID}"

Name "${NOM}"
OutFile "..\dist\VerrouUSB-installateur-${VERSION}.exe"
RequestExecutionLevel user
InstallDir "$LOCALAPPDATA\Programs\${ID}"
SetCompressor /SOLID lzma
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1036 "ProductName" "${NOM}"
VIAddVersionKey /LANG=1036 "FileDescription" "Installateur de ${NOM}"
VIAddVersionKey /LANG=1036 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1036 "LegalCopyright" ""

!define MUI_ICON "..\src\VerrouUSB\app.ico"
!define MUI_UNICON "..\src\VerrouUSB\app.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\VerrouUSB.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Choisir ma clé USB maintenant"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "French"

Function .onInit
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_ICONSTOP ".NET Framework 4.8 est nécessaire. Il est fourni avec Windows 11 et les versions récentes de Windows 10." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Section
  ; Mise à jour : ferme l'appli déjà lancée avant de remplacer le fichier.
  IfFileExists "$INSTDIR\VerrouUSB.exe" 0 +2
    ExecWait '"$INSTDIR\VerrouUSB.exe" --quitter'
  SetOutPath "$INSTDIR"
  File "..\src\VerrouUSB\bin\Release\net48\VerrouUSB.exe"
  WriteUninstaller "$INSTDIR\Desinstaller.exe"
  CreateShortcut "$SMPROGRAMS\${NOM}.lnk" "$INSTDIR\VerrouUSB.exe"
  WriteRegStr HKCU "${UNINST}" "DisplayName" "${NOM}"
  WriteRegStr HKCU "${UNINST}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST}" "DisplayIcon" "$INSTDIR\VerrouUSB.exe"
  WriteRegStr HKCU "${UNINST}" "UninstallString" '"$INSTDIR\Desinstaller.exe"'
  WriteRegStr HKCU "${UNINST}" "QuietUninstallString" '"$INSTDIR\Desinstaller.exe" /S'
  WriteRegDWORD HKCU "${UNINST}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  ExecWait '"$INSTDIR\VerrouUSB.exe" --quitter'
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${ID}"
  DeleteRegKey HKCU "${UNINST}"
  Delete "$SMPROGRAMS\${NOM}.lnk"
  Delete "$APPDATA\${ID}\reglages.json"
  RMDir "$APPDATA\${ID}"
  Delete "$INSTDIR\VerrouUSB.exe"
  Delete "$INSTDIR\Desinstaller.exe"
  RMDir "$INSTDIR"
SectionEnd
