#!/bin/bash
# t11 FASE A (rodar COM a trava do Unity já pega por quem chama; SEM Play; < 2 min): patch pontual em Rival.cs (pipa do NPC
# tremendo), relendo o arquivo do disco na hora; compila; se aparecer error CS, devolve o Rival.cs de antes do patch.
# Não mexe na trava do Unity (quem chamou solta). Usa a trava de arquivo travas/Rival.cs.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/agentes_12-11/t11_pipas_tremendo"; cd "$T" || exit 1
DEST="$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs"; TR="$T/agentes_12-11/travas/Rival.cs"
LOGU="$LOCALAPPDATA/Unity/Editor/Editor.log"
log() { echo "[$(date +%H:%M:%S)] $*"; }
R() { timeout $(( ${2:-60} + 30 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*' | head -1; }
esperar_compilar() { for i in $(seq 1 80); do r=$(R so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 3; done; log "$r"; }

r=$(R so_play.cs 50); log "$r"
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { log "editor em Play/compilando (ou sem resposta): NÃO apliquei"; exit 1; }

# trava do arquivo (t13/t29 também mexem em arquivos da pipa)
for i in $(seq 1 30); do mkdir "$TR" 2>/dev/null && break; log "Rival.cs travado por outro agente, esperando"; sleep 5; done
[ -d "$TR" ] || { log "não peguei a trava do Rival.cs"; exit 1; }
echo "t11 $(date +%H:%M)" > "$TR/dono.txt"
soltar_arq() { rm -f "$TR/dono.txt"; rmdir "$TR" 2>/dev/null; }

python "$P/patch_rival.py" "$DEST" --conferir > "$P/conferir.txt"; c=$(cat "$P/conferir.txt"); log "conferência do patch: $c"
if [[ "$c" == "JA_APLICADO" ]]; then soltar_arq; log "já estava aplicado"; exit 0; fi
[[ "$c" == "APLICA" ]] || { soltar_arq; log "Rival.cs mudou (trecho não achado): NÃO apliquei — chamar o t11"; exit 2; }

BK="$P/antes/Rival_antes_aplicar_$(date +%H%M%S).cs"; cp "$DEST" "$BK"
n0=$(wc -c < "$LOGU")
r=$(R so_play.cs 50); [[ "$r" == *"play=False"* ]] || { soltar_arq; log "entrou em Play: NÃO apliquei"; exit 1; }
python "$P/patch_rival.py" "$DEST" || { soltar_arq; exit 2; }
log "Rival.cs com o patch (3 trechos)"
R estado.cs 240 >/dev/null; sleep 3; esperar_compilar
if tail -c +$n0 "$LOGU" | grep -a "Rival.cs.*error CS\|error CS.*Rival"; then
  log "ERRO DE COMPILAÇÃO no Rival.cs: desfazendo"; cp "$BK" "$DEST"; R estado.cs 240 >/dev/null; sleep 3; esperar_compilar; soltar_arq; exit 1
fi
if tail -c +$n0 "$LOGU" | grep -a "error CS" | head -5; then log "AVISO: há error CS de OUTRO arquivo (acima) — o Rival.cs não aparece nele"; fi
log "compilou: 0 error CS no Rival.cs"
soltar_arq
echo "APLICADO $(date +%H:%M) — Rival.cs (3 trechos, patch_rival.py), 0 error CS; cópia de antes: $BK" >> "$P/relatorio.md"
git -C "$T/.." status --short PipaVerse-Unity63/ProjectSettings
