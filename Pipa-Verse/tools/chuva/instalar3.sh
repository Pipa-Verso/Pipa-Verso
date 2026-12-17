#!/bin/bash
# Chuva etapa 2: só copia se (1) Unity fora do Play AGORA e (2) os arquivos compartilhados em Assets ainda são os do backup.
T="D:/Pipa Verse/Pipa-Verse/tools"
A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
E="$T/chuva/espera3"; BK="$T/chuva/backup/etapa2b"
for f in Scripts/GTA4/Mundo/ClimaHorario.cs Scripts/GTA4/Mundo/ChuvaGotas.cs Scripts/JogoClima.cs Scripts/Audio/SonsCidade.cs Shaders/CeuNublado.shader Resources/Clima/ConfigChuva.asset Scripts/GTA4/Mundo/ConfigChuva.cs; do
  cmp -s "$A/$f" "$BK/$(basename $f)" || { echo "ABORTADO: $f mudou em Assets desde o backup (outra sessão?)"; exit 2; }
done
EST=$(bash "$T/rs.sh" so_play.cs 60); echo "$EST" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
echo "$EST" | grep -q 'play=False' || { echo "ABORTADO: Unity em Play (ou sem resposta)"; exit 1; }
cd "$E" && find . -type f | while read f; do mkdir -p "$A/$(dirname "$f")"; cp -f "$f" "$A/$f"; echo "copiado $f"; done
