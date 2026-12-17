#!/bin/bash
# Chuva etapa 1: copia a pasta de espera para Assets/PipaVerse SÓ se o Unity estiver fora do Play (conferido NA HORA).
T="D:/Pipa Verse/Pipa-Verse/tools"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
E="$T/chuva/${ESPERA:-espera}"
EST=$(bash "$T/rs.sh" so_play.cs 60)
echo "$EST"
echo "$EST" | grep -q 'play=False' || { echo "ABORTADO: Unity em Play (ou sem resposta)"; exit 1; }
cd "$E" && find . -type f | while read f; do mkdir -p "$A/$(dirname "$f")"; cp -f "$f" "$A/$f"; echo "copiado $f"; done
