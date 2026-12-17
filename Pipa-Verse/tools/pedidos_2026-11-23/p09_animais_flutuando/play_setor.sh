#!/bin/bash
# P09 — censo dos bichos num setor (coordenador 25/11 21:1x; um setor por Play, lei de carregar por partes). Só mede: nada em Assets.
# Uso: play_setor.sh <tag> <x> <y> <z> "<nome>"   (chamado com a trava JÁ pega pelo P09). Todos os bichos a 60 m do jogador, 12 h,
# pata de apoio mín/máx por tipo na régua −1…+8 mm e a lista de quem está fora.
set -u
TAG="$1"; X="$2"; Y="$3"; Z="$4"; NOME="$5"
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_$TAG"; mkdir -p "$E"; LOG="$W/medidas/$TAG.log"; M="$W/medidas"
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null; log "trava solta"; }
grep -q "^P09" "$T/.trava_unity/dono.txt" 2>/dev/null || { echo "trava não está com o P09 — nada feito"; exit 1; }
log "trava pega ($NOME)"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
reiniciar || { fechar_editor; qs; soltar; exit 1; }
if entrar && pronto "$X" "$Y" "$Z" "$NOME"; then
  censo "${TAG}_censo" 12 40 60
  foto2 "${TAG}_bicho" cao_rua -1; foto2 "${TAG}_gato" gato -1; foto2 "${TAG}_galinha" galinha -1
fi
sair; fechar_editor; qs; soltar
f="$M/${TAG}_censo.txt"
if [ -s "$f" ]; then
  log "$NOME — por tipo (máx / mín em m; régua −1…+8 mm):"
  grep -a "^[a-z_A-Z]* | [0-9]" "$f" | grep -av "^morador\|^pessoa\|^empinador" | awk -F'|' '{gsub(/,/,"."); mx=$4+0; mn=$5+0; printf "  %s: %d seres, %.3f / %.3f %s\n", $1, $2, mx, mn, (mx<=0.008 && mn>=-0.001)?"[dentro]":"[FORA]"}' | tee -a "$LOG"
  log "fora da régua (PIORES / MAIS ENTERRADOS, só bichos):"
  sed -n '/^PIORES/,$p' "$f" | grep -a "^  " | grep -av "^  morador\|^  pessoa\|^  empinador" | cut -c1-160 | tee -a "$LOG"
else log "$NOME SEM MEDIDA"; fi
log "$NOME: $(( ($(date +%s) - T0) / 60 )) min; QualitySettings $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado"
( cd "$REPO"; P="tools/pedidos_2026-11-23/p09_animais_flutuando"; L=("$P/medidas" "$P/estado_$TAG" "$P/play_setor.sh" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  G2=(); for x in "${L[@]}"; do [ -e "$x" ] || git ls-files --error-unmatch "$x" >/dev/null 2>&1 && G2+=("$x"); done
  git add -A -- "${G2[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): censo dos bichos — $NOME (régua −1…+8)

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${G2[@]}" && log "commit: $(git log -1 --format='%h %s' | cut -c1-80)" )
