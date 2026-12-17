#!/bin/bash
# Chuva etapa 4: instala SÓ com o Unity fora do Play (e sem compilar). Uso: bash instalar.sh
T="D:/Pipa Verse/Pipa-Verse/tools"
EST=$(bash "$T/rs.sh" so_play.cs 60); echo "$EST" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
echo "$EST" | grep -q 'play=False' || { echo "ABORTADO: Unity em Play (ou sem resposta)"; exit 1; }
python "$T/chuva/etapa4/instalar.py"
