@echo off
rem P11 25/11/2026 - abre o Blender AO VIVO (com janela) no arquivo do RECORTE do moletom (versao 3, NAO aprovada: nao passou no criterio),
rem pose parado, original a esquerda e recorte a direita. Nao salva nada. Antes confere o alerta de memoria.
if exist "%~dp0..\..\.PARAR_MEMORIA" (
  echo Existe tools\.PARAR_MEMORIA: memoria baixa, NAO abrir o Blender agora.
  pause
  exit /b 3
)
start "" "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" "%~dp0..\..\..\Avatar\APROVAR_moletom_recorte_2026-11-25.blend" --python "%~dp0abrir_recorte.py"
