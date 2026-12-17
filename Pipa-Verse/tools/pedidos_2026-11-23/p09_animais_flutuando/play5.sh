#!/bin/bash
# P09 — UM Play (método do Eduardo de 25/11 15:55: um editor, um Play; a trava fica só enquanto trabalho). Nada gravado em Assets.
# Espera a tools/.trava_unity soltar (confere a cada 20 s), pega, abre o editor, mede, sai, fecha, QualitySettings DEPOIS de fechar,
# rmdir da trava na hora, commit por caminho. Medidas: Cachorro_Mandado (D) solto/escada/descendo; capivara SOBRE pedra seca às 12 h;
# gato da diária e cão que persegue (C); regressão de cães de rua, gatos e galinhas; fotos de câmera livre (foto2).
set -u
eval "$(sed -n '/^set -u/,/^# -* roteiro/p' "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p09_animais_flutuando/vaga5.sh")"
E="$W/estado_play5"; mkdir -p "$E"; LOG="$W/medidas/play5.log"
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null; log "trava solta"; }
# 1. espera a trava (sem perguntar), pega
while :; do
  [ -e "$T/.PARAR_MEMORIA" ] && { sleep 20; continue; }
  if mkdir "$T/.trava_unity" 2>/dev/null; then echo "P09 — UM Play — $(date '+%d/%m %H:%M')" > "$T/.trava_unity/dono.txt"; break; fi
  sleep 20
done
log "trava pega"; T0=$(date +%s); save_ok; rm -f "$E/CORTOU"
if rs so_play.cs 20 | grep -q "play=False compilando=False"; then log "editor já aberto e livre: uso este"; else reiniciar || { fechar_editor; qs; soltar; exit 1; }; fi
if entrar; then
  if pronto 36 4 5 "Vila"; then
    censo p5_vila 15 30 90 sem_esperar; rastro p5_mandado_livre cachorro_missao 0 30; sleep 2; censo_ok p5_vila
    arg p09_censo "mandado 5.5 1.5 45.5 1.2 levar" 40 | tee -a "$LOG"; rastro p5_mandado_escada cachorro_missao 0 14
    arg p09_censo "mandado 5.5 0.3 49.5 5" 40 | tee -a "$LOG"; rastro p5_mandado_desce cachorro_missao 0 6
    gato_cao p5
    arg p09_censo "hora 12" 30 >/dev/null; foto2 p5_mandado cachorro_missao 0; foto2 p5_gato gato 0
  fi
  if pronto -195 0.5 -248 "margem do lago"; then
    arg p09_censo "hora 12" 30 >/dev/null; r=$(arg p09_censo "pedra_seca 0" 60); log "pedra: $r"
    if echo "$r" | grep -q "4/4 cantos"; then sleep 3; censo p5_lago_pedra 12 15 25; foto2 p5_capivara_pedra mata_Capivara 0
    else log "capivara sem as 4 patas sobre a pedra — SEM MEDIDA"; fi
  fi
fi
sair; fechar_editor; qs; soltar
log "QualitySettings depois de fechar: $(git -C "$REPO" status --short PipaVerse-Unity63/ProjectSettings/QualitySettings.asset | wc -l) modificado; Play+editor $(( ($(date +%s) - T0) / 60 )) min"
# resumo
M="$W/medidas"
for t in cao_rua gato galinha cachorro_missao gato_missao cao_atras mata_Capivara; do
  log "  $t: $(pior "$M/p5_vila.txt" "$M/p5_gato_foge.txt" "$M/p5_gato_segue.txt" "$M/p5_cao_atras.txt" "$M/p5_lago_pedra.txt" "$t")"; done
for f in p5_mandado_livre p5_mandado_escada p5_mandado_desce; do [ -s "$M/$f.txt" ] && log "  $f: $(sed -n 2p "$M/$f.txt")"; done
[ -s "$M/p5_lago_pedra.txt" ] && log "  pedra: $(grep -a "SOBRE PEDRA\|DENTRO DE OBJETO" "$M/p5_lago_pedra.txt" | tr '\n' ' ' | cut -c1-250)"
( cd "$REPO"; P="tools/pedidos_2026-11-23/p09_animais_flutuando"; F=("$P/medidas" "$P/estado_play5" "$P/play5.sh" "production/qa/evidence/pedidos_2026-11-23/p09_animais_flutuando")
  git add -A -- "${F[@]}"; Au=$(git log -1 --format=%an); Me=$(git log -1 --format=%ae)
  git -c user.name="$Au" -c user.email="$Me" commit -q -m "test(p09): um Play — Cachorro_Mandado com a D, capivara sobre pedra seca, gato da diária/cão que persegue, regressão e fotos de câmera livre

Story: pedidos-2026-11-23 P09

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "${F[@]}" && log "commit: $(git log -1 --format='%h %s' -- "$P/play5.sh" | cut -c1-80)" )
