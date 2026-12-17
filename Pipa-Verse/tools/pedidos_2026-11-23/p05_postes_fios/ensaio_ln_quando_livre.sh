#!/bin/bash
# P05 (26/11): ensaio a seco Vila + Laje Nova SÓ com a máquina livre (sem trava/Unity de outro). Se um agente pegar a trava no meio,
# mata o meu Python na hora (não repetir o Play derrubado de 01:39) e espera de novo. Passos: iso_v2 → sim_ops → obstáculo (gerar + conferir).
P="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios"; T="D:/Pipa Verse/Pipa-Verse/tools"; cd "$P"
# 26/11 02:25: UMA cadeia só (às 02:10 rodaram duas e escreveram o mesmo obstaculos_pipa_ISO.bytes ao mesmo tempo)
PIDF="$P/medidas/.ensaio_pid"; if [ -f "$PIDF" ] && kill -0 "$(cat "$PIDF")" 2>/dev/null; then echo "já há um ensaio vivo ($(cat "$PIDF")): saio"; exit 0; fi
echo $$ > "$PIDF"; trap 'rm -f "$PIDF"' EXIT
livre() { [ ! -d "$T/.trava_unity" ] || return 1   # 26/11 02:40: QUALQUER trava conta como ocupada, inclusive a do P05 (na vaga, quem ensaia é o p05_isolador_v2.sh)
          [ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count")" = "0" ]; }
passo() {   # $1 = rótulo, resto = comando
  local rot="$1"; shift
  while true; do
    until livre; do sleep 20; done
    echo "== $rot começa $(date +%T)"; "$@" > "medidas/ensaio_$rot.txt" 2>&1 & PID=$!
    while kill -0 $PID 2>/dev/null; do if ! livre; then echo "   trava/Unity de outro apareceu $(date +%T): mato o $rot e espero"; kill -9 $PID 2>/dev/null; sleep 3; kill -0 $PID 2>/dev/null && echo "   (não consegui matar o $PID)"; continue 2; fi; sleep 5; done
    wait $PID; echo "   $rot terminou $(date +%T) (código $?)"; tail -5 "medidas/ensaio_$rot.txt" | cut -c1-260; return
  done; }
export PYTHONIOENCODING=utf-8
passo iso_v2 python iso_v2.py
passo sim python sim_ops.py patch_ops_isolador.txt "v2 Vila+LN"
OPS=patch_ops_isolador.txt passo obst_gerar python obstaculos_disco.py
OPS=patch_ops_isolador.txt passo obst_conferir python conferir_obstaculos.py obstaculos_pipa_ISO.bytes
echo "== ensaio completo $(date +%T)"
