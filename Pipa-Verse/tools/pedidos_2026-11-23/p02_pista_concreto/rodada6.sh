#!/bin/bash
# 23/11/2026 (P02 albedo neutro, decisão do coordenador). Com a trava. Uso: rodada4.sh medir <prefixo> | aplicar | tudo
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p02b_intertravado"; M="$P/medidas"; MC="$T/pedidos_2026-11-23/p02_pista_concreto/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; cd "$T"
source <(sed -n '/^rs()/,/^sair()/p' "$P/rodada.sh")
medir() { cp -p "$SAVE/jogador.json" "$P/save/jogador.json"; md5sum "$SAVE/jogador.json"; entrar
  sed "s#@ARG@#$1#g" "$RS/p02_tinta_iter.cs" > "$RS/p02tmp_medir2.cs"; rm -f "$MC/it_$1.txt"
  echo "-- medir2: $(rs p02tmp_medir2.cs 60)"; for i in $(seq 1 250); do sleep 5; [ -f "$MC/it_$1.txt" ] && break; [ -f "$T/.PARAR_MEMORIA" ] && break; done; cat "$MC/it_$1.txt"; sair
  md5sum "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }; }
aplicar() { parar; echo "-- albedo: $(rs p02_albedo_aplicar.cs 120)"; cat "$T/pedidos_2026-11-23/p02_pista_concreto/albedo_log.txt"; grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log"; }
echo "== $(date +%T) $1 $2"
case "$1" in medir) medir "$2";; aplicar) aplicar;; tudo) medir antes_albedo; aplicar; medir depois_albedo;; esac
echo "== fim $(date +%T)"
