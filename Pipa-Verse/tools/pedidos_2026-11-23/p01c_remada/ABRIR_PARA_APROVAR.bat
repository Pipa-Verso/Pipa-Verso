@echo off
rem P01c 24/11/2026 - abre o Blender AO VIVO (com janela) no arquivo de aprovacao da remada, ja na acao xl_remar_v2,
rem quadro 32, avatar calcado, vista nos pes, parado. Nao salva nada. Antes de abrir confere o alerta de memoria.
if exist "%~dp0..\..\.PARAR_MEMORIA" (
  echo Existe tools\.PARAR_MEMORIA: memoria baixa, NAO abrir o Blender agora.
  pause
  exit /b 3
)
start "" "C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" "%~dp0..\..\..\Animacoes\Blender\APROVAR_skate_remada_2026-11-23.blend" --python "%~dp0abrir_para_aprovar.py"
