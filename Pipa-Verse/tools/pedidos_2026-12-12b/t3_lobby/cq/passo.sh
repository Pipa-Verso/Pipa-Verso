#!/usr/bin/env bash
# T3 CORRETOR: ajudantes do Play. Uso: bash passo.sh <acao> [arg]
#   rs <arquivo.cs> [arg]   -> roda tools/ue/rs/<arquivo> (com @ARG@ trocado numa cópia t3cq_tmp_*.cs)
#   cap <nome>              -> print da tela em cq/fotos/<nome>.png
#   clicar <texto|nome>     -> onClick do botão do lobby
#   conta <acao> [Nome]     -> node contas_cq.js
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; RS="$T/ue/rs"; CQ="$T/pedidos_2026-12-12b/t3_lobby/cq"
mkdir -p "$CQ/fotos"
rodar() { local f="$1"; local a="${2:-}"; local n="t3cq_tmp_$(basename "$f" .cs)_$$.cs"; sed "s#@ARG@#${a//#/\\#}#g" "$RS/$f" > "$RS/$n"; bash "$T/rs.sh" "$n" 90 | tail -3; rm -f "$RS/$n"; }
case "$1" in
  rs) rodar "$2" "${3:-}";;
  cap) rodar cap_tela.cs "t3cq_$2"; sleep 2; mv -f "$T/historia/cap2/missao/fotos/t3cq_$2.png" "$CQ/fotos/$2.png" 2>/dev/null && echo "foto $2" || echo "SEM FOTO $2";;
  clicar) rodar t3_clicar.cs "$2";;
  conta) (cd "$CQ" && node contas_cq.js "$2" "${3:-}");;
esac
