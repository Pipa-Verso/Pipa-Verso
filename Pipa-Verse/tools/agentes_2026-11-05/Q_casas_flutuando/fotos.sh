#!/bin/bash
# uso: bash fotos.sh antes|depois  — fotos em Play rente à base (q2_foto_base.cs; câmera do jogo, ScreenCapture)
F="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/foto_arg.txt"; T="D:/Pipa Verse/Pipa-Verse/tools"
fase="$1"
while read -r casa ang; do
  [ -z "$casa" ] && continue
  echo "set $casa 7 0.3 $ang" > "$F"; bash "$T/rs.sh" q2_foto_base.cs 30 | grep -o '"result":"[^"]*"'
  sleep 3
  echo "foto ${fase}_${casa}_a${ang}.png" > "$F"; bash "$T/rs.sh" q2_foto_base.cs 30 | grep -o '"result":"[^"]*"'
  sleep 3
done <<LISTA
CasaNova_Praca_0530_Praca_Casa1_c5 0
CasaNova_Praca_0530_Praca_Casa1_c5 90
CasaNova_Praca_0530_Praca_Casa1_c5 180
CasaNova_Praca_0530_Praca_Casa1_c5 270
CasaNova_Praca_0545_Praca_Casa1_c5 0
CasaNova_Praca_0545_Praca_Casa1_c5 90
CasaNova_Praca_0545_Praca_Casa1_c5 180
CasaNova_Praca_0545_Praca_Casa1_c5 270
CasaNova_Praca_0565_Praca_Casa1_c1 0
CasaNova_Praca_0565_Praca_Casa1_c1 90
CasaNova_Praca_0565_Praca_Casa1_c1 180
CasaNova_Praca_0565_Praca_Casa1_c1 270
CasaNova_Praca_0535_Praca_Casa1_c3 0
CasaNova_Praca_0535_Praca_Casa1_c3 90
CasaNova_Praca_0535_Praca_Casa1_c3 180
CasaNova_Praca_0535_Praca_Casa1_c3 270
CasaNova_Quadras_0438_Praca_Casa1_c5 0
CasaNova_Quadras_0438_Praca_Casa1_c5 90
CasaNova_Quadras_0438_Praca_Casa1_c5 180
CasaNova_Quadras_0438_Praca_Casa1_c5 270
CasaNova_T07_0020_Praca_Casa1_c2 0
CasaNova_T07_0020_Praca_Casa1_c2 90
CasaNova_T07_0020_Praca_Casa1_c2 180
CasaNova_T07_0020_Praca_Casa1_c2 270
CasaNova_Quadras_0001_Mecanica 0
CasaNova_Quadras_0001_Mecanica 90
CasaNova_Quadras_0001_Mecanica 180
CasaNova_Quadras_0001_Mecanica 270
LISTA
echo fim > "$F"; bash "$T/rs.sh" q2_foto_base.cs 30 | grep -o '"result":"[^"]*"'
