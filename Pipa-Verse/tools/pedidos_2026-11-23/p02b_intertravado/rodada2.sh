#!/bin/bash
# 23/11/2026 (P02b + cor do concreto do P02). Com a trava. Uso: rodada2.sh play1 | play2
#  play1: Play setores -> fotos p02b_antes -> cor orig + 2 tintas candidatas -> sai.  play2: Play -> fotos p02b_depois -> cor final -> sai.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p02b_intertravado"; M="$P/medidas"; MC="$T/pedidos_2026-11-23/p02_pista_concreto/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; mkdir -p "$M" "$P/save"; cd "$T"
source <(sed -n '/^rs()/,/^sair()/p' "$P/rodada.sh")
cor() { sed "s#@ARG@#$1#g" "$RS/p02_cor.cs" > "$RS/p02tmp_cor.cs"; local pre=${1%% *}; rm -f "$MC/cor_$pre.txt"
  echo "-- cor $1: $(rs p02tmp_cor.cs 60)"; for i in $(seq 1 40); do sleep 5; [ -f "$MC/cor_$pre.txt" ] && break; [ -f "$T/.PARAR_MEMORIA" ] && break; done; cat "$MC/cor_$pre.txt"; }
O="$1"; echo "== $(date +%T) $O"
cp -p "$SAVE/jogador.json" "$P/save/jogador.json"; cp -p "$SAVE/jogador.json.bak" "$P/save/jogador.json.bak" 2>/dev/null; md5sum "$SAVE/jogador.json"
entrar
if [ "$O" = play1 ]; then fotos p02b_antes; cor "orig orig"; cor "t1 0.80,0.84,0.90"; cor "t2 0.70,0.75,0.83"; fi
if [ "$O" = play2 ]; then fotos p02b_depois; cor "final orig"; fi
if [ "$O" = play4 ] || [ "$O" = play45 ]; then sed "s#@ARG@#obst orig#g" "$RS/p02_obst.cs" > "$RS/p02tmp_cor.cs"; rm -f "$MC/cor_obst.txt"
  echo "-- obst: $(rs p02tmp_cor.cs 60)"; for i in $(seq 1 60); do sleep 5; [ -f "$MC/cor_obst.txt" ] && break; done; cat "$MC/cor_obst.txt"; fi
if [ "$O" = play5 ] || [ "$O" = play45 ]; then sed "s#@ARG@#longe orig#g" "$RS/p02_longe.cs" > "$RS/p02tmp_cor.cs"; rm -f "$MC/cor_longe.txt"
  echo "-- longe: $(rs p02tmp_cor.cs 60)"; for i in $(seq 1 60); do sleep 5; [ -f "$MC/cor_longe.txt" ] && break; done; cat "$MC/cor_longe.txt"; fi
if [ "$O" = play6 ]; then for X in "p02_obst.cs:obst2" "p02_longe2.cs:longe2"; do f=${X%%:*}; pre=${X##*:}; sed "s#@ARG@#$pre orig#g" "$RS/$f" > "$RS/p02tmp_cor.cs"; rm -f "$MC/cor_$pre.txt"
  echo "-- $pre: $(rs p02tmp_cor.cs 60)"; for i in $(seq 1 70); do sleep 5; [ -f "$MC/cor_$pre.txt" ] && break; done; cat "$MC/cor_$pre.txt"; done; fi
if [ "$O" = play7 ]; then sed "s#@ARG@#longe3 orig#g" "$RS/p02_longe4.cs" > "$RS/p02tmp_cor.cs"; rm -f "$MC/cor_longe3.txt"
  echo "-- longe3: $(rs p02tmp_cor.cs 60)"; for i in $(seq 1 70); do sleep 5; [ -f "$MC/cor_longe3.txt" ] && break; done; cat "$MC/cor_longe3.txt"; fi
if [ "$O" = play3 ]; then sed "s#@ARG@#p02b_depois2#g" "$RS/p02b_fotos2.cs" > "$RS/p02btmp_fotos.cs"; rm -f "$M/p02b_depois2_fotos_log.txt"
  echo "-- fotos2: $(rs p02btmp_fotos.cs 60)"; for i in $(seq 1 80); do sleep 6; [ -f "$M/p02b_depois2_fotos_log.txt" ] && break; done; cat "$M/p02b_depois2_fotos_log.txt"; fi
sair
md5sum "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { echo "save MUDOU: devolvendo"; cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
echo "== fim $(date +%T)"
