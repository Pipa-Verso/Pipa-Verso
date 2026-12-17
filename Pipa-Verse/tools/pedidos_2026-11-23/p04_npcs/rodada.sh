#!/bin/bash
# 23/11/2026 (P04 NPCs): entra no Play (cidade por setores, sem gravar) e roda o censo. Uso: bash rodada.sh entrar | censo <tag> <seg> [raio] | arg "<ARG>"
# Quem chama pega/solta a trava do Unity. Save do Eduardo: copiado antes e conferido (md5) depois.
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; W="$T/pedidos_2026-11-23/p04_npcs"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
arg() { sed "s#@ARG@#$1#g" "$RS/p04_censo.cs" > "$RS/p04tmp.cs"; rs p04tmp.cs "${2:-60}"; }
case "$1" in
  entrar)
    cp "$SAVE" "$W/save/jogador_$(date +%H%M%S).json"; md5sum "$SAVE"
    r=$(rs so_play.cs 20); echo "$r"
    if ! echo "$r" | grep -q "play=True"; then
      rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
      for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
      rs fundo_on.cs 30; sleep 3
      for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
      sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 20
    fi
    rs p04_dlg.cs 30;;   # diálogo do Cap. 1 do save do Eduardo deixava a câmera de conversa presa no Marreco (só no teste)
  censo) arg "medir $2 $3 ${4:-90}" 30; sleep $(( $3 + 5 )); arg "ler" 30;;
  arg) arg "$2" "${3:-60}";;
  sair) rs parar_play.cs 30; sleep 10; md5sum "$SAVE";;
esac
