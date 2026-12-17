#!/bin/bash
# 26/11/2026 (ANDAR_NPCS) — velocidade natural dos clipes andar_jogador e correr MEDIDA NO CLIPE, sem Play (≈ 2 min).
#   bash tools/pedidos_2026-11-23/p04_npcs/jbq_clipes.sh
# Pega a trava, abre o editor SEM entrar em Play, roda ue/rs/natural_clipes.cs pela fila de comandos, fecha e solta. Não grava nada no projeto.
# Resultado: medidas/natural_clipes.txt (natural de cada clipe, apoio/voo, passos por segundo, validação pelo andar e a conta fechada do correr).
# A correção (jbn/const/aplicar_natural_genies_correr.py <N>) fica PRONTA e NÃO é aplicada por este roteiro.
set -u
T="D:/Pipa Verse/Pipa-Verse/tools"; W="$T/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$T"
log() { echo "$(date +%H:%M:%S) [jbq] $*" | tee -a "$M/jb.log"; }
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && log "TRAVA SOLTA"; }
unity() { tasklist | grep -i '^Unity.exe'; }
py() { PYTHONIOENCODING=utf-8 python -I -X utf8 "$@"; }
py "$W/jb_seco_rs.py" ue/rs/natural_clipes.cs > "$M/jb_seco_rs.txt" 2>&1 || { log "natural_clipes.cs não compila a seco ($(grep -a 'erro(s)' "$M/jb_seco_rs.txt" | tr '\n' ' ' | cut -c1-200)) — nem pego a trava"; exit 3; }
mkdir .trava_unity 2>/dev/null || { log "trava ocupada ($(cat .trava_unity/dono.txt 2>/dev/null)) — nada feito"; exit 2; }
echo "ANDAR5_CLIPES — $(date '+%d/%m %H:%M') (natural dos clipes andar_jogador e correr medida no clipe; editor SEM Play, ~2 min)" > .trava_unity/dono.txt; log "TRAVA MINHA"
py - <<'PY' > /dev/null 2>&1
p = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/fila_trava.txt"
try:
    raw = open(p, "rb").read(); nl = b"\r\n" if b"\r\n" in raw else b"\n"
    open(p, "wb").write(nl.join(l for l in raw.split(nl) if not l.lstrip(b"\xef\xbb\xbf").startswith(b"ANDAR5_CLIPES")))
except OSError: pass
PY
[ -e "$T/.PARAR_MEMORIA" ] && { log ".PARAR_MEMORIA — nada feito"; soltar; exit 4; }
[ -n "$(unity)" ] && { log "há um Unity aberto com a trava livre — nada feito"; soltar; exit 5; }
[ -e "$D/Temp/UnityLockfile" ] && { log "Temp/UnityLockfile VELHO sem editor aberto: o editor abriria em Error! — PARO (não apaguei o arquivo)"; soltar; exit 13; }
LIV=$(powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr -d '\r' | tr ',' '.'); awk -v l="$LIV" 'BEGIN{exit !(l >= 9)}' || { log "só $LIV GB livres (< 9) — nada feito"; soltar; exit 8; }
sair() { bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"; exit "$1"; }
bash "$W/jb_play.sh" abrir > /dev/null 2>&1
bash rs.sh p04_ping.cs 20 2>&1 | grep -q "play=False" || { log "o editor não respondeu fora do Play — fecho e PARO"; sair 14; }
rm -f "$M/natural_clipes.txt"
R=$(timeout 140 bash rs.sh natural_clipes.cs 100 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3 | tr '\n' ' '); log "natural_clipes: ${R:0:500}"
bash "$W/jb_play.sh" fechar > /dev/null 2>&1; [ -z "$(unity)" ] && soltar || log "EDITOR AINDA ABERTO — trava mantida"
if [ -e "$M/natural_clipes.txt" ]; then grep -a -E "^===|N1 \(|N2 \(|APOIO \(|movimento de raiz|VALIDAÇÃO|HOJE:|COM NaturalGenies|JOGADOR a|NPC a|abaixo do teto|velocidade em que o teto" "$M/natural_clipes.txt" | cut -c1-330 | while IFS= read -r l; do log "$l"; done
  grep -a -q "MÉTODO VÁLIDO" "$M/natural_clipes.txt" && log "método validado pelo andar: a conta do correr vale; a correção (aplicar_natural_genies_correr.py <N>) está pronta e NÃO foi aplicada" || log "MÉTODO REPROVADO pela validação do andar: NÃO usar o número do correr"
else log "SEM o arquivo medidas/natural_clipes.txt — o script não rodou até o fim"; fi
log "save $(md5sum "$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json" | cut -c1-8); nada foi gravado no projeto"
