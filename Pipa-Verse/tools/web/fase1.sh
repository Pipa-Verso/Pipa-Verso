#!/bin/bash
# Fase 1 da cópia Web: importa como WebGL, aplica texturas/áudio/config e mede as malhas (Unity em batchmode só na CÓPIA)
"/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget WebGL \
  -projectPath "D:/Pipa Verse/PipaVerse-Web" \
  -executeMethod PipaVerse.Web.WebOtimizar.Fase1 \
  -logFile "D:/Pipa Verse/Pipa-Verse/tools/web/unity_fase1.log"
echo "saida=$?"
