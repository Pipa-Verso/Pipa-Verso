; Ganchos do instalador NSIS do launcher do Pipa Verso (Tauri 2).
; O launcher grava a pasta do jogo em HKCU\Software\PipaVerso\PastaJogo.

!macro NSIS_HOOK_PREUNINSTALL
  ${If} $UpdateMode <> 1
    ReadRegStr $R0 HKCU "Software\PipaVerso" "PastaJogo"
    ${If} $R0 != ""
    ${AndIf} ${FileExists} "$R0\.pipaverso\estado.json"
      MessageBox MB_YESNO|MB_ICONQUESTION "Apagar também o jogo Pipa Verso?$\r$\n$\r$\n$R0$\r$\n$\r$\nSe escolher Não, o jogo fica nessa pasta e o launcher acha ele de novo se você instalar outra vez." /SD IDNO IDNO pv_manter_jogo
        RMDir /r "$R0"
        DeleteRegValue HKCU "Software\PipaVerso" "PastaJogo"
      pv_manter_jogo:
    ${EndIf}
    ; sessão (criptografada) e configurações do launcher
    RMDir /r "$LOCALAPPDATA\com.pipaverso.launcher"
  ${EndIf}
!macroend
