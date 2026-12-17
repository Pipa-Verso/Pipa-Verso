#!/bin/bash
# 23/11/2026 (P02b): com a trava do Unity na mão. antes (Play setores: fotos/raios) -> aplicar (fora do Play, só assets) -> depois (fotos/raios)
# + prova da pista na distância Medio do P02 (p02_medio.cs) no mesmo Play. Save do Eduardo copiado e conferido (cmp).
# Uso: rodada.sh [antes|aplicar|depois|tudo]
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p02b_intertravado"; M="$P/medidas"; M2="$T/pedidos_2026-11-23/p02_pista_concreto/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; mkdir -p "$M" "$P/save"; cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
parar() { [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA existe: não abro nada"; exit 3; }; }
entrar() { parar
  for i in $(seq 1 30); do r=$(rs so_play.cs 20); echo "$r" | grep -q "compilando=False" && break; sleep 5; done; echo "editor: $r"
  rs sem_gravar.cs 30; rs play_on.cs 30; sleep 25
  for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; sleep 5; done; echo "play: $r"
  rs fundo_on.cs 30; sleep 3
  for i in $(seq 1 30); do r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done; echo "cidade: $r"
  sleep 15; rs continuar_sem_gravar.cs 40; sleep 25; rs fundo_on.cs 30; rs db_modo_livre.cs 40; sleep 8; rs db_modo_livre.cs 40; sleep 10; }
fotos() { sed "s#@ARG@#$1#g" "$RS/p02b_fotos.cs" > "$RS/p02btmp_fotos.cs"; rm -f "$M/$1_fotos_log.txt"
  echo "-- fotos $1: $(rs p02btmp_fotos.cs 60)"; for i in $(seq 1 70); do sleep 6; [ -f "$M/$1_fotos_log.txt" ] && break; done; cat "$M/$1_fotos_log.txt"; }
medio() { rm -f "$M2/medio_log.txt"; echo "-- medio: $(rs p02_medio.cs 60)"; for i in $(seq 1 60); do sleep 6; [ -f "$M2/medio_log.txt" ] && break; done; cat "$M2/medio_log.txt"; }
sair() { rs parar_play.cs 40; for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=False" && break; sleep 5; done; echo "saiu: $r"; rs com_gravar.cs 30; }
O="${1:-tudo}"; echo "== $(date +%T) P02b $O"
cp -p "$SAVE/jogador.json" "$P/save/jogador.json"; cp -p "$SAVE/jogador.json.bak" "$P/save/jogador.json.bak" 2>/dev/null; md5sum "$SAVE/jogador.json"
if [ "$O" = antes ] || [ "$O" = tudo ]; then entrar; fotos p02b_antes; sair; fi
if [ "$O" = aplicar ] || [ "$O" = tudo ]; then parar; echo "-- aplicar: $(rs p02b_aplicar.cs 300)"; cat "$P/aplicar_log.txt"; grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"; fi
if [ "$O" = depois ] || [ "$O" = tudo ]; then entrar; fotos p02b_depois; medio; sair; fi
md5sum "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { echo "save MUDOU: devolvendo"; cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
echo "== fim $(date +%T)"
