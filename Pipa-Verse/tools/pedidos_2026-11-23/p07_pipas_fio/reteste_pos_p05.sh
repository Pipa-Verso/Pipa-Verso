#!/bin/bash
# P07 — reteste logo depois que o P05 gerar Resources/obstaculos_pipa.bytes novo (p05_obstaculos_gerar.cs).
# Pré: trava do Unity na mão (dono.txt "P07 ..."), editor aberto FORA do Play, compilado, < 8 GB, sem tools/.PARAR_MEMORIA.
# Faz: Play por setores (save de teste) → 2 min naturais ("reteste_nat|120") → 1 rodada provocada (6 enroscos, "reteste_prov|150")
# → distância de cada gancho ao fio visível → sai do Play → devolve o save (cmp). Resultados em medidas/reteste_*.
set -e
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; cd "$T"
parar() { [ -e "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: parei"; exit 1; }; true; }
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
parar
(cd "$P" && bash save.sh guardar)
bash "$P/guarda_livre.sh" &
bash rs.sh play_on.cs 30 | res
until bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True'; do sleep 8; done
for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 10; done
until bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]'; do sleep 10; done
bash rs.sh db_modo_livre.cs 30 | res
bash rs.sh p07_play_leve.cs 30 | res   # nível 0 do streaming + sem multidão/trânsito (empinadores e fios ficam)
for i in $(seq 1 40); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 20 ] && break; sleep 10; done
parar; (cd "$P" && bash rodar.sh "reteste_nat|120" | res)
until [ -e "$P/medidas/reteste_nat_resumo.txt" ] || grep -qs GUARDA "$P/medidas/guarda_livre.log"; do sleep 10; done
parar; (cd "$P" && bash rodar.sh "reteste_prov|150" | res); sleep 8
sed "s#@ARG@#6#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
until [ -e "$P/medidas/reteste_prov_resumo.txt" ] || grep -qs GUARDA "$P/medidas/guarda_livre.log"; do sleep 10; done
G=$(grep -ho 'gancho=([^)]*)' "$P/medidas/reteste_nat_resumo.txt" "$P/medidas/reteste_prov_resumo.txt" | sed 's/gancho=(//; s/)//; s/ //g' | paste -sd';')
[ -n "$G" ] && { sed "s#@ARG@#$G#" "$R/p07_fio_visivel.cs" > "$R/p07_fio_visivel_r.cs"; bash rs.sh p07_fio_visivel_r.cs 120 | res; }
touch "$P/guarda_fim"
bash rs.sh parar_play.cs 30 | res
until bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False'; do sleep 5; done
(cd "$P" && bash save.sh devolver)
grep -E "enroscos no período|PipasEnroscadas|quadro:" "$P/medidas/reteste_nat_resumo.txt" "$P/medidas/reteste_prov_resumo.txt"
