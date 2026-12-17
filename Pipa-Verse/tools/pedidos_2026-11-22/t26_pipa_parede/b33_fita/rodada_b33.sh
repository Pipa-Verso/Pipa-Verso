#!/bin/bash
# 25/11/2026 (T26 b33) — RODADA ÚNICA para uma vez de ~14 min no Unity, em três etapas com tetos próprios. Não deixa nada aplicado.
# Rodar em primeiro plano, com a trava já nossa (tools/.trava_unity/dono.txt contendo "RODADA_b33" ou "T26"):
#   bash "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b33_fita/rodada_b33.sh"
#   opções: --seco        só imprime o que faria (as conferências de leitura rodam; nada é gravado, o Unity não é tocado)
#           --so-coleta   só a etapa C
#           --so-patch    só a etapa P (pula C e S: aplica o b33 SEM o aval do simulador)
#
# (C) COLETA  etapa_C.sh: jogo ORIGINAL + b32_fita/coleta_aplicar.py + lote; 16 casos M; grava rodada_b33_resultados/b33c_log.txt e
#             b33c_b32_coleta.txt; sai do Play, FECHA o Unity e desfaz (md5). Teto 340 s (Play 270 s); estimado ~285 s.
# (S) SIMULADOR fora do Unity: python b33_fita/sim33.py --coleta … (teto 60 s) -> rodada_b33_resultados/sim_saida.txt.
#             Só segue se a coleta "SERVE" e o simulador der PASSA (>= 95% a <= 8 mm, 0 mm dentro, trecho <= 5%).
# (P) PATCH   etapa_P.sh: b33_fita/aplicar.py (CaudaFisica + teste) + lote + fotos; abre o Unity, 16 casos M, fotos de perto, lê
#             "RESUMO b33 …" e "VEREDITO b33"; sai do Play, fecha o Unity e DESFAZ TUDO (md5). Teto 420 s (Play 340 s); estimado ~300 s.
#             A reaplicação definitiva (se VEREDITO b33: PASSA) é feita depois, com o Unity fechado:  python b33_fita/aplicar.py --aplicar
# Total: tetos 340 + 60 + 420 = 820 s (13 min 40 s); estimado ~10 min.
# Memória (nas etapas C e P): começa só com mais de 10 GB livres; com o editor recém-aberto só entra no Play com >= 10 GB livres;
# sai do Play aos 6,5 GB livres ou com tools/.PARAR_MEMORIA.
# Códigos de saída: 0 ok; 2 uso; 5 a coleta não serve; 6 o simulador não deu PASSA (o b33 NÃO foi aplicado); outro = o da etapa que falhou.
AQUI="$(cd "$(dirname "$0")" && pwd)"; PP="$(dirname "$AQUI")"; P22="$(dirname "$PP")"
RES="$P22/rodada_b33_resultados"; AND="$P22/RODADA_b33_andamento.txt"
USO="uso: rodada_b33.sh [--seco] [--so-coleta | --so-patch]"
SECO=0; MODO=tudo
for a in "$@"; do
  case "$a" in
    --seco) SECO=1;;
    --so-coleta) [ $MODO = tudo ] || { echo "$USO"; exit 2; }; MODO=coleta;;
    --so-patch) [ $MODO = tudo ] || { echo "$USO"; exit 2; }; MODO=patch;;
    *) echo "$USO"; exit 2;;
  esac
done
ARGS=(); [ $SECO = 1 ] && ARGS=(--seco)
T0=$(date +%s)
log() { if [ $SECO = 1 ]; then echo "[$(date '+%d/%m %H:%M:%S') +$(( $(date +%s) - T0 ))s] $*"; else echo "[$(date '+%d/%m %H:%M:%S') +$(( $(date +%s) - T0 ))s] $*" | tee -a "$AND"; fi; }
log "=== RODADA_b33 ($MODO$( [ $SECO = 1 ] && echo ', SECO: nada é executado')): C coleta (teto 340 s) -> S simulador (teto 60 s) -> P patch b33 (teto 420 s)"

if [ $MODO != patch ]; then
  log "=== ETAPA C — coleta (jogo ORIGINAL + coleta b32 no teste)"
  bash "$AQUI/etapa_C.sh" "${ARGS[@]}"; rc=$?
  if [ $rc != 0 ]; then log "=== ETAPA C terminou com código $rc: NÃO sigo para o simulador nem para o patch (ver RODADA_b33_andamento.txt)"; exit $rc; fi
  if [ $MODO = coleta ]; then log "=== fim (--so-coleta): depois, fora do Unity: python b33_fita/sim33.py --coleta rodada_b33_resultados/b33c_b32_coleta.txt"; exit 0; fi

  COL="$RES/b33c_b32_coleta.txt"; LOGC="$RES/b33c_log.txt"; SAI="$RES/sim_saida.txt"
  log "=== ETAPA S — simulador fora do Unity (teto 60 s)"
  if [ $SECO = 1 ]; then
    echo "    + grep '^VEREDITO b32 coleta: SERVE' rodada_b33_resultados/b33c_log.txt   (não serve / não existe: encerra, código 5, NÃO aplica o b33)"
    echo "    + timeout 60 python b33_fita/sim33.py --coleta rodada_b33_resultados/b33c_b32_coleta.txt > rodada_b33_resultados/sim_saida.txt"
    echo "      (código 0 = PASSA -> etapa P; 1 = NÃO PASSA, 2 = coleta vazia, 124 = não terminou em 60 s -> encerra, código 6, NÃO aplica o b33)"
  else
    if [ ! -f "$COL" ] || ! grep -q "^VEREDITO b32 coleta: SERVE" "$LOGC" 2>/dev/null; then
      log "=== ETAPA S: a coleta NÃO SERVE ou não existe — NÃO aplico o b33. $(grep -m1 '^VEREDITO b32 coleta' "$LOGC" 2>/dev/null | tr -d '\r' | cut -c1-300) | arquivo da coleta: $( [ -f "$COL" ] && echo existe || echo 'NÃO existe')"
      exit 5
    fi
    PYTHONIOENCODING=utf-8 timeout 60 python "$AQUI/sim33.py" --coleta "$COL" > "$SAI" 2>&1; rs=$?
    grep "^coleta:\|^ANTES\|^DEPOIS\|^PREVISÃO" "$SAI" 2>/dev/null | cut -c1-500 | while read -r l; do log "  simulador: $l"; done
    if [ $rs != 0 ]; then
      log "=== ETAPA S: o simulador NÃO deu PASSA (código $rs; 1 = não passa, 2 = coleta vazia, 124 = não terminou em 60 s) — NÃO aplico o b33 e encerro. Saída inteira: rodada_b33_resultados/sim_saida.txt. Para medir o b33 mesmo assim: rodada_b33.sh --so-patch"
      exit 6
    fi
    log "=== ETAPA S: simulador PASSA em $(( $(date +%s) - T0 )) s de rodada — sigo para o patch"
  fi
fi

log "=== ETAPA P — patch b33 (pouso geométrico) + teste + lote + fotos; desfaz tudo no fim"
bash "$AQUI/etapa_P.sh" "${ARGS[@]}"; rc=$?
log "=== RODADA_b33 fim: etapa P com código $rc; total $(( $(date +%s) - T0 )) s. Ler em rodada_b33_resultados/b33_log.txt: RESUMO b33 regra / medida / custo e VEREDITO b33. Nada ficou aplicado; se PASSA, aplicar depois com o Unity fechado: python b33_fita/aplicar.py --aplicar"
exit $rc
