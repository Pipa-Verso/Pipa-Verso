#!/bin/bash
# 26/11/2026: UM Play só para medir o peso do jogo PARADO (sem teleporte): logo ao entrar no jogo (onde o save começa) e na Vila
# depois de 90 s no mesmo lugar. Só leitura: nada em Assets. Uso: bash peso_play.sh <tag>  (pega e solta a trava sozinho).
set -u
TAGP="${1:-peso1}"
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
W11="$W/play11.sh"; eval "$(python -I -X utf8 -c "
s=open(r'$W11',encoding='utf-8').read(); i=s.index('dentro() {'); j=s.index('# ------------------------------------------------------------------ roteiro')
print('\n'.join(l for l in s[i:j].split('\n') if not l.startswith('grep -q \"^P09\"')))")"
P="$T/pedidos_2026-11-23/peso_jogo"; LOG="$P/$TAGP.log"; M="$W/medidas"
log() { echo "$(date '+%d/%m %H:%M:%S') $*" | tee -a "$LOG"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null; log "trava solta"; }
peso() { local r; r=$(timeout 60 bash "$T/rs.sh" peso_jogo_play.cs 40 2>&1 | tail -n 1 | grep -o '"result":"[^"]*' | cut -c11-900); log "PESO $1: $r"; }
detalhe() { timeout 120 bash "$T/rs.sh" peso_setores_texturas.cs 90 2>&1 | tail -n 1 > "$P/${TAGP}_$1.json"
  python -I -X utf8 -c "
import json,sys
l=open(sys.argv[1],encoding='utf-8',errors='replace').read(); i=l.find('{')
try:
  d,_=json.JSONDecoder().raw_decode(l[i:]); print(d.get('result') or d.get('diagnostics'))
except Exception as e: print('sem leitura', l[:200])" "$P/${TAGP}_$1.json" | tee -a "$LOG" | head -45; }
while [ -d "$T/.trava_unity" ] || [ -n "$(tasklist | grep -i '^Unity.exe')" ]; do [ -e "$T/.PARAR_MEMORIA" ] && { echo PARAR_MEMORIA; exit 0; }; sleep 5; done
mkdir "$T/.trava_unity" || { echo "trava pega por outro"; exit 0; }
echo "COORD — peso do jogo parado ($TAGP) — $(date +%H:%M)" > "$T/.trava_unity/dono.txt"
save_ok
for i in 1 2 3 4 5 6; do mata_ociosos; l=$(livre); awk "BEGIN{exit !($l >= 20)}" && break; sleep 15; done
log "livre $(livre) GB antes de abrir o editor"
awk "BEGIN{exit !($(livre) >= 20)}" || { log "menos de 20 GB livres — não abro"; soltar; exit 8; }
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar; then
  sleep 20; peso "entrada (onde o save começa)"; detalhe entrada
  arg p09_censo "tp -8 6.5 -20" 40 >/dev/null; sleep 20; peso "Vila 20 s"
  sleep 35; peso "Vila 55 s"; sleep 35; peso "Vila 90 s parado"; detalhe vila90
fi
sair; fechar_editor; qs; save_ok; soltar
log "fim; QualitySettings $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado"
