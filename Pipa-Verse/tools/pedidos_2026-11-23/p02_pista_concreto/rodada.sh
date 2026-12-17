#!/bin/bash
# 23/11/2026 (P02): rodada completa com a trava do Unity na mão (quem chama pega e solta).
#   1) Play da cidade (setores, Continuar sem gravar, mundo livre) -> fotos/raios "antes" -> sai do Play
#   2) fora do Play: p02_aplicar.cs (religa o Skate_deck, cria Skate_deck_medio, fura o terreno sob o bowl)
#   3) Play de novo -> fotos/raios "depois" -> sai do Play; save do Eduardo copiado antes e conferido (cmp) no fim.
# Uso: rodada.sh [antes|aplicar|depois|tudo]   (padrão: tudo)
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p02_pista_concreto"; M="$P/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
mkdir -p "$M" "$P/save"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
parar() { [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA existe: não abro nada"; exit 3; }; }
entrar() {
  parar
  for i in $(seq 1 30); do r=$(rs so_play.cs 20); echo "$r" | grep -q "compilando=False" && break; sleep 5; done; echo "editor: $r"
  rs sem_gravar.cs 30
  rs play_on.cs 30; sleep 25
  for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
  rs fundo_on.cs 30; sleep 3
  for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
  sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10
}
fotos() {
  sed "s#@ARG@#$1#g" "$RS/${FOTOS_CS:-p02_fotos.cs}" > "$RS/p02tmp_fotos.cs"
  rm -f "$M/$1_fotos_log.txt"
  echo "-- fotos $1: $(rs p02tmp_fotos.cs 60)"
  for i in $(seq 1 70); do sleep 6; [ -f "$M/$1_fotos_log.txt" ] && break; done
  cat "$M/$1_fotos_log.txt" 2>/dev/null
}
sair() { rs parar_play.cs 40; for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=False" && break; sleep 5; done; echo "saiu: $r"; rs com_gravar.cs 30; }
O="${1:-tudo}"
echo "== $(date +%T) P02 $O"
cp -p "$SAVE/jogador.json" "$P/save/jogador.json" 2>/dev/null; cp -p "$SAVE/jogador.json.bak" "$P/save/jogador.json.bak" 2>/dev/null
md5sum "$SAVE/jogador.json" | tee "$P/save/md5_antes.txt"
if [ "$O" = antes ] || [ "$O" = tudo ]; then entrar; fotos antes; sair; fi
if [ "$O" = aplicar ] || [ "$O" = tudo ]; then parar; echo "-- aplicar: $(rs p02_aplicar.cs 600)"; cat "$P/aplicar_log.txt"; fi
if [ "$O" = depois ] || [ "$O" = tudo ]; then entrar; fotos depois; sair; fi
if [ "$O" = medio ]; then entrar; rm -f "$M/medio_log.txt"; echo "-- medio: $(rs p02_medio.cs 60)"; for i in $(seq 1 60); do sleep 6; [ -f "$M/medio_log.txt" ] && break; done; cat "$M/medio_log.txt"; sair; fi
md5sum "$SAVE/jogador.json" | tee "$P/save/md5_depois.txt"
cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { echo "save MUDOU: devolvendo"; cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
echo "== fim $(date +%T)"
