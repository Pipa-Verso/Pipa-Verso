#!/bin/bash
# P09_DEVOLVER (26/11): sem Play, sem abrir o editor. Rodar SÓ com as travas pegas à mão (dono "P09 — devolver — hora") e o Unity fechado.
# Volta ApoioNoChao.cs e AnimaisCidade.cs à versão de antes do Play 11 (1bbdb4ca2^): saem O/R, O/DA e A2, commitados com piora medida
# (regra do coordenador: nada fica com piora). Cópia datada antes; prova por md5, git e busca; commit só desses caminhos; solta.
set -u
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; W="$T/pedidos_2026-11-23/p09_animais_flutuando"; A="PipaVerse-Unity63/Assets/PipaVerse/Scripts"
LOG="$W/medidas/devolver_1bbdb.log"; log() { echo "$(date '+%d/%m %H:%M:%S') $*" | tee -a "$LOG"; }
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null && grep -q "^P09" "$T/.trava_codigo/dono.txt" 2>/dev/null || { echo "travas não estão com o P09 — nada feito"; exit 1; }
tasklist //FI "IMAGENAME eq Unity.exe" 2>/dev/null | grep -qi unity.exe && { log "ABORTA: Unity aberto — nada feito"; exit 1; }
cd "$R"; H=$(date +%H%M)
for f in Mundo/ApoioNoChao.cs Animais/AnimaisCidade.cs; do cp "$A/$f" "$W/antes/$(basename $f .cs)_com_OR_ODA_A2_$H.cs"; git show "1bbdb4ca2^:$A/$f" > "$A/$f"; done
log "ApoioNoChao $(md5sum < "$A/Mundo/ApoioNoChao.cs" | cut -c1-8) (esperado 48fd34b9) | Cachorro $(md5sum < "$A/Demo/Cachorro.cs" | cut -c1-8) (fd8ff924)"
log "busca 'P09 O|(A2)': $(grep -c "P09 O\|(A2)" "$A/Mundo/ApoioNoChao.cs" "$A/Animais/AnimaisCidade.cs" | tr '\n' ' ')"
Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
git -c user.name="$Au" -c user.email="$Me" commit -q -m "revert(p09): O/R, O/DA e A2 saem (commitados em 1bbdb4ca2 com piora medida: gato da diária +12 cm, cão que persegue −71 mm) — ApoioNoChao.cs e AnimaisCidade.cs voltam a 1bbdb4ca2^

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$A/Mundo/ApoioNoChao.cs" "$A/Animais/AnimaisCidade.cs" && log "commit $(git log -1 --format=%h)"
log "git status dos dois: $(git status --short -- "$A/Mundo/ApoioNoChao.cs" "$A/Animais/AnimaisCidade.cs" | wc -l) (0 = limpo)"
rm -f "$T/.trava_unity/dono.txt" "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_unity" "$T/.trava_codigo"; log "travas soltas"
sed -i '/^P09_DEVOLVER/d' "$T/agentes_12-11/fila_trava.txt"
