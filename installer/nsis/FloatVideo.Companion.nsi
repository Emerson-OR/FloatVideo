Unicode True
RequestExecutionLevel user

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"

!define APP_NAME "FloatVideo Companion"
!define APP_VERSION "0.1.0"

!define HOST_MANIFEST "com.floatvideo.native_host.json"

!define HOST_KEY "Software\Google\Chrome\NativeMessagingHosts\com.floatvideo.native_host"

!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\FloatVideoCompanion"

!define OUTPUT_DIR "..\..\native-host\FloatVideo.NativeHost\bin\Release\installer"

!include "${OUTPUT_DIR}\payload.nsh"

Name "${APP_NAME}"

OutFile "${OUTPUT_DIR}\FloatVideo-Companion-Setup-${APP_VERSION}-win-x64.exe"

InstallDir "$LOCALAPPDATA\Programs\FloatVideo Companion"

SetCompressor /SOLID lzma

ShowInstDetails show
ShowUninstDetails show

!define MUI_ABORTWARNING

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Spanish"


!macro CheckExistingHost ROOT VIEW

    SetRegView ${VIEW}

    ClearErrors

    ReadRegStr $0 ${ROOT} "${HOST_KEY}" ""

    ${IfNot} ${Errors}

        MessageBox MB_ICONSTOP|MB_OK \
            "Ya existe un Native Host de FloatVideo registrado. La instalacion no lo sobrescribira."

        Abort

    ${EndIf}

!macroend


Function .onInit

    SetShellVarContext current

    ${IfNot} ${RunningX64}

        MessageBox MB_ICONSTOP|MB_OK \
            "FloatVideo Companion requiere un entorno Windows de 64 bits."

        Abort

    ${EndIf}

    StrCpy $INSTDIR "$LOCALAPPDATA\Programs\FloatVideo Companion"

    !insertmacro CheckExistingHost HKCU 64
    !insertmacro CheckExistingHost HKCU 32

    !insertmacro CheckExistingHost HKLM 64
    !insertmacro CheckExistingHost HKLM 32

    SetRegView 64

    ClearErrors

    ReadRegStr $0 HKCU "${UNINSTALL_KEY}" "DisplayName"

    ${IfNot} ${Errors}

        MessageBox MB_ICONSTOP|MB_OK \
            "Ya existe una instalacion de FloatVideo Companion."

        Abort

    ${EndIf}

    IfFileExists "$INSTDIR\*.*" existing_directory continue_init

    existing_directory:

        MessageBox MB_ICONSTOP|MB_OK \
            "El directorio de instalacion ya existe. No se sobrescribira."

        Abort

    continue_init:

FunctionEnd


Section "FloatVideo Companion"

    SetShellVarContext current
    SetRegView 64

    SetOutPath "$INSTDIR\app"

    ClearErrors

    !insertmacro InstallPayload

    IfErrors install_failed

    File /oname=${HOST_MANIFEST} "native-host-manifest.json"

    IfErrors install_failed

    WriteUninstaller "$INSTDIR\Uninstall.exe"

    IfErrors install_failed

    ClearErrors

    WriteRegStr HKCU "${HOST_KEY}" "" "$INSTDIR\app\${HOST_MANIFEST}"

    IfErrors install_failed

    WriteRegStr HKCU "${UNINSTALL_KEY}" \
        "DisplayName" "${APP_NAME}"

    WriteRegStr HKCU "${UNINSTALL_KEY}" \
        "DisplayVersion" "${APP_VERSION}"

    WriteRegStr HKCU "${UNINSTALL_KEY}" \
        "Publisher" "FloatVideo"

    WriteRegStr HKCU "${UNINSTALL_KEY}" \
        "InstallLocation" "$INSTDIR"

    WriteRegStr HKCU "${UNINSTALL_KEY}" \
        "UninstallString" '"$INSTDIR\Uninstall.exe"'

    WriteRegDWORD HKCU "${UNINSTALL_KEY}" \
        "NoModify" 1

    WriteRegDWORD HKCU "${UNINSTALL_KEY}" \
        "NoRepair" 1

    IfErrors install_failed

    Goto install_complete

    install_failed:

        ReadRegStr $0 HKCU "${HOST_KEY}" ""

        ${If} $0 == "$INSTDIR\app\${HOST_MANIFEST}"

            DeleteRegValue HKCU "${HOST_KEY}" ""

        ${EndIf}

        DeleteRegKey HKCU "${UNINSTALL_KEY}"

        !insertmacro RemovePayload

        Delete "$INSTDIR\app\${HOST_MANIFEST}"

        Delete "$INSTDIR\Uninstall.exe"

        SetOutPath "$TEMP"

        RMDir "$INSTDIR\app"
        RMDir "$INSTDIR"

        SetErrorLevel 1

        MessageBox MB_ICONSTOP|MB_OK \
            "La instalacion fallo. Se intento retirar los componentes instalados."

        Abort

    install_complete:

SectionEnd


Function un.onInit

    SetShellVarContext current
    SetRegView 64

    ${If} $INSTDIR != "$LOCALAPPDATA\Programs\FloatVideo Companion"

        MessageBox MB_ICONSTOP|MB_OK \
            "Directorio de desinstalacion inesperado."

        Abort

    ${EndIf}

    MessageBox MB_OKCANCEL|MB_ICONINFORMATION \
        "Restaura la opacidad y cierra Opera antes de desinstalar FloatVideo Companion." \
        IDOK proceed_uninstall

    Abort

    proceed_uninstall:

FunctionEnd


Section "Uninstall"

    SetShellVarContext current
    SetRegView 64

    ClearErrors

    ReadRegStr $0 HKCU "${HOST_KEY}" ""

    ${If} $0 == "$INSTDIR\app\${HOST_MANIFEST}"

        ClearErrors

        DeleteRegValue HKCU "${HOST_KEY}" ""

        IfErrors uninstall_failed

    ${EndIf}

    ClearErrors

    !insertmacro RemovePayload

    IfErrors uninstall_failed

    Delete "$INSTDIR\app\${HOST_MANIFEST}"

    IfErrors uninstall_failed

    DeleteRegKey HKCU "${UNINSTALL_KEY}"

    IfErrors uninstall_failed

    Delete "$INSTDIR\Uninstall.exe"

    SetOutPath "$TEMP"

    RMDir "$INSTDIR\app"
    RMDir "$INSTDIR"

    Goto uninstall_complete

    uninstall_failed:

        MessageBox MB_ICONSTOP|MB_OK \
            "No se pudieron retirar todos los componentes. Cierra Opera y vuelve a intentarlo."

        SetErrorLevel 1

        Abort

    uninstall_complete:

SectionEnd