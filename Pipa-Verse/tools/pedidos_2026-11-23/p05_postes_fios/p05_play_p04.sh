#!/bin/bash
# P05 (25/11 16:00, ordem do Eduardo): entra no Play ÚNICO aberto pelo P04 — sem trava, sem abrir/fechar o editor, sem sair do Play.
# Espera tools/.play_p05_pode; fotos do Poste_RE_0654 (praça, 13_2); se sobrar tempo nos 3 min, Poste_33 (Vila, -1_1); cria tools/.play_p05_fim.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; M="$T/pedidos_2026-11-23/p05_postes_fios/medidas"
cd "$T"
rs() { timeout $(( ${2:-60} + 30 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -2; }
rsa() { sed "s#@ARG@#$2#g" "$RS/$1" > "$RS/p05tmp_$1"; rs "p05tmp_$1" "${3:-60}"; }
echo "esperando tools/.play_p05_pode $(date +%T)"; until [ -e "$T/.play_p05_pode" ]; do sleep 3; done
INI=$(date +%s); echo "pode: $(date +%T) | $(rs so_play.cs 20)"
rm -f "$T/.play_p05_fim" "$M/ceu3_13_2_fotos_log.txt" "$M/ceu3_-1_1_fotos_log.txt"
echo "praça: $(rsa p05_fotos_p04.cs 'ceu3|13_2')"
while [ ! -e "$M/ceu3_13_2_fotos_log.txt" ] && [ $(( $(date +%s) - INI )) -lt 170 ]; do sleep 2; done
if [ $(( $(date +%s) - INI )) -lt 100 ] && [ -e "$M/ceu3_13_2_fotos_log.txt" ]; then
  echo "Vila: $(rsa p05_fotos_p04.cs 'ceu3|-1_1')"
  while [ ! -e "$M/ceu3_-1_1_fotos_log.txt" ] && [ $(( $(date +%s) - INI )) -lt 170 ]; do sleep 2; done
fi
touch "$T/.play_p05_fim"; sleep 3; echo "fim: $(date +%T) ($(( $(date +%s) - INI )) s) — Play continua aberto (quem fecha é o P04)"
cat "$M"/ceu3_*_fotos_log.txt 2>/dev/null
