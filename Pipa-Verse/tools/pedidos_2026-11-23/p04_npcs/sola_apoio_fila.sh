#!/bin/bash
# 26/11 (P04 SOLA DO APOIO): UMA vaga (um Play) com um aplicador, e julga. Uso: bash sola_apoio_fila.sh <tag> [aplicar.py]
# A trava: se tools/.trava_unity já é minha ("SOLA" no dono.txt), usa; senão tenta pegar UMA vez (sem laço de espera) e sai se não der.
# Com <aplicar.py>: aplica com o editor FECHADO (trava na mão) antes de abrir. Se o Play NÃO terminar com 0 — erro de compilação, editor
# que não abre, memória, Play que não entra, qualquer motivo — o aplicador é DESFEITO, e só então a trava é solta, depois de conferir com
# git status que PesNoChaoNpc.cs e Demo/Missao.cs voltaram ao HEAD. Se não voltaram, grava no log e NÃO solta a trava.
TAG="${1:?tag}"; AP="${2:-}"; R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"
A1="PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"; A2="PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs"; A3="PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/LimitePernasNpc.cs"; F="$R/$A1"
log() { echo "$(date +%H:%M:%S) [sola_fila] $*" | tee -a "$M/rodada2.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "trava solta"; }
cd "$T"
if ! grep -q "SOLA" .trava_unity/dono.txt 2>/dev/null; then
  mkdir .trava_unity 2>/dev/null && echo "SOLA — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt || { echo "NAO PEGUEI: $(cat .trava_unity/dono.txt 2>/dev/null)"; echo "RC_VAGA=1"; exit 1; }
fi
log "trava minha ($TAG)"
[ -e .PARAR_MEMORIA ] && { log ".PARAR_MEMORIA: paro, nada gravado"; soltar; echo "RC_VAGA=5"; exit 5; }
for i in 1 2 3 4 5 6 7 8; do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done
tasklist | grep -qi "^Unity.exe" && { log "Unity de outro aberto: nada gravado"; soltar; echo "RC_VAGA=99"; exit 3; }
ANTES=$(cd "$R" && git status --short -- "$A1" "$A2" "$A3")
[ -n "$ANTES" ] && [ -n "$AP" ] && { log "Assets já diferente do HEAD antes de aplicar ($ANTES): não aplico por cima"; soltar; echo "RC_VAGA=97"; exit 6; }
if [ -n "$AP" ]; then python -I "$AP" > "$M/sola_apoio_aplicar_$TAG.txt" 2>&1; ra=$?; log "$(tr '\n' ' ' < "$M/sola_apoio_aplicar_$TAG.txt" | cut -c1-220)"
  if [ $ra != 0 ]; then D0=$(cd "$R" && git status --short -- "$A1" "$A2" "$A3"); [ -n "$D0" ] && { log "patch não encaixou e Assets NÃO está no HEAD ($D0): trava MANTIDA"; echo "RC_VAGA=96"; exit 7; }
    log "patch não encaixou; nada gravado"; soltar; echo "RC_VAGA=98"; exit 4; fi; fi
NAO_SOLTAR=1 REF2="$R/$A2" REF3="$R/$A3" bash "$W/sola_apoio_vaga.sh" "$TAG" "$F" > "$M/sola_apoio_vaga_$TAG.txt" 2>&1; rc=$?
if [ $rc != 0 ] && [ -n "$AP" ]; then
  log "o Play não terminou com 0 (rc $rc): desfaço o aplicador"
  for i in 1 2 3 4 5 6; do tasklist | grep -qi "^Unity.exe" || break; sleep 5; done
  if tasklist | grep -qi "^Unity.exe"; then log "Unity ainda aberto: NÃO gravo em Assets; aplicador continua aplicado; trava MANTIDA"; echo "RC_VAGA=$rc"; exit $rc; fi
  python -I "$AP" --desfazer 2>&1 | tr '\n' ' ' | cut -c1-200 | tee -a "$M/rodada2.log"; echo
  DEP=$(cd "$R" && git status --short -- "$A1" "$A2" "$A3")
  if [ -n "$DEP" ]; then log "DEPOIS DE DESFAZER Assets NÃO voltou ao HEAD ($DEP): trava MANTIDA"; echo "RC_VAGA=$rc"; exit $rc; fi
  log "Assets de volta ao HEAD (conferido com git status)"; [ -f "$M/sola_apoio_${TAG}_erros_cs.txt" ] && cut -c1-400 "$M/sola_apoio_${TAG}_erros_cs.txt"
fi
# 26/11 05:55: copia DATADA dos csv brutos e do custo ANTES de qualquer leitura (o juiz so le depois)
DATA=$(date +%Y-%m-%d_%H%M); for x in "$M"/sola_apoio_${TAG}_*_quadros.csv "$M"/custo_real_${TAG}_*.txt "$M"/custo_proprio_${TAG}.txt "$M"/biomecanica_${TAG}_*.txt; do [ -f "$x" ] && cp "$x" "${x%.*}_$DATA.${x##*.}"; done
# com o Play em 0 e ANTES de soltar a trava (editor fechado): julga tudo e roda a decisao (POS_PLAY). Decisao com saida != 0 = NAO FICA: desfaz o aplicador.
if [ $rc = 0 ] && [ -n "${POS_PLAY:-}" ]; then ( cd "$W" && for q in medidas/sola_apoio_${TAG}_*_quadros.csv; do [ -f "$q" ] || continue; t=$(basename "$q" _quadros.csv); t=${t#sola_apoio_}; case "$t" in *_20[0-9][0-9]-*) continue;; esac; python -I julga_sola_apoio.py "$t" > /dev/null 2>&1; done )
  python -I "$POS_PLAY" "$TAG" > "$M/sola_apoio_decisao_$TAG.txt" 2>&1; rd=$?; log "$(tr '\n' ' ' < "$M/sola_apoio_decisao_$TAG.txt" | cut -c1-900)"
  if [ $rd != 0 ] && [ -n "$AP" ]; then log "a decisao foi NAO FICA: desfaco o aplicador"; python -I "$AP" --desfazer 2>&1 | tr '\n' ' ' | cut -c1-200 | tee -a "$M/rodada2.log"; echo
    DEP=$(cd "$R" && git status --short -- "$A1" "$A2" "$A3"); if [ -n "$DEP" ]; then log "DEPOIS DE DESFAZER Assets NAO voltou ao HEAD ($DEP): trava MANTIDA"; echo "RC_VAGA=$rc DECISAO=nao_fica"; exit 30; fi; log "Assets de volta ao HEAD (conferido com git status)"; fi; fi
soltar
echo "RC_VAGA=$rc $(date +%H:%M:%S)"; cd "$W" && for l in loja vila pelada centro campao degrau vilacomlim vilasemlim vilafaixa mal20 mal60 rampacomlim rampasemlim vilaantes vilaagora campaoantes campaoagora rampa base A B C D G Ebase E todas rampacomv6c rampasemv6c; do [ -f "medidas/sola_apoio_${TAG}_${l}_quadros.csv" ] && python -I julga_sola_apoio.py "${TAG}_$l" 2>&1 | cut -c1-360; done
exit $rc   # 26/11 02:50: sem isto a saida era a do ultimo teste de arquivo (1 quando nao ha csv do Centro), com RC_VAGA=0
