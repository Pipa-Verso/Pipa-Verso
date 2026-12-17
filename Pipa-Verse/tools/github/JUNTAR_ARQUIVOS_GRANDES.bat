@echo off
rem Pipa Verse: junta os arquivos maiores que 100 MB que estao em pedacos (.parte000...). Rode antes de abrir o Unity ou o Blender.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0juntar_arquivos_grandes.ps1"
pause
