#!/bin/bash
# 07/12/2026 madrugada — fotos de prova no .exe NOVO (roteiro_noite.txt): save do Eduardo copiado antes e conferido/devolvido depois;
# a pasta conferir/ sai de perto do .exe (build limpa) e vai para production/qa/evidence/build-2026-12-07.
R="D:/Pipa Verse/Pipa-Verse"; C="$R/tools/pedidos_2026-12-06/compilar"; B="D:/Pipa Verse/PipaVerse-Web/Build/Windows"
SV="$(cygpath -m "$LOCALAPPDATA")/../LocalLow/Pipa Verse/Pipa Verse/save"; BK="$C/save_antes_fotos_noite"; EV="$R/production/qa/evidence/build-2026-12-07"
[ -f "$B/PipaVerse.exe" ] || { echo "sem .exe"; exit 1; }
tasklist | grep -q "^Unity.exe" && { echo "Unity aberto: feche antes (memória)"; exit 1; }
[ -e "$BK" ] && mv "$BK" "${BK}_$(date +%H%M%S)"; cp -rp "$SV" "$BK" && echo "save copiado ($(ls "$BK" | wc -l) arquivos)"
[ -d "$B/conferir" ] && mv "$B/conferir" "$C/conferir_antigo_$(date +%H%M%S)"
echo "$(date +%T) abrindo o jogo com o roteiro"
( cd "$B" && timeout 1800 ./PipaVerse.exe -conferir "$(cygpath -w "$C/roteiro_noite.txt")" -logFile "$(cygpath -w "$C/player_fotos_noite.log")" ); echo "$(date +%T) jogo saiu com código $?"
dif=0; for f in "$BK"/*; do cmp -s "$f" "$SV/$(basename "$f")" || { echo "save DIFERENTE: $(basename "$f") — devolvendo"; cp -p "$f" "$SV/"; dif=1; }; done
[ $dif = 0 ] && echo "save idêntico (cmp)"
mkdir -p "$EV"; [ -d "$B/conferir" ] && { cp -p "$B/conferir/"* "$EV/" && mv "$B/conferir" "$C/conferir_noite_$(date +%H%M%S)"; }
echo "fotos: $(ls "$EV"/*.png 2>/dev/null | wc -l) em $EV"; cat "$EV/conferir.txt" 2>/dev/null | cut -c1-140 | head -30
grep -a -c "Exception" "$C/player_fotos_noite.log" | sed 's/^/exceções no log do jogo: /'
echo "FIM FOTOS"
