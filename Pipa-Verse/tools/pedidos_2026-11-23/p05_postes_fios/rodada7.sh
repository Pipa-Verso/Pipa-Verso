#!/bin/bash
# P05 (24/11, rodada 7, à prova de queda): fotos de Play dos 7 postes de luz na posição FINAL (lado da praça), UMA célula por entrada,
# Unity REINICIADO antes de cada uma, teleporte direto para a célula e espera da Vila descarregar (o Play nasce na Vila).
# Retomada: pula a célula que já tem medidas/depois7_<cel>_fotos_log.txt. Commit por caminho a cada foto (sem push).
# No começo: devolve o save (md5 5e2f…) e o QualitySettings caso a rodada anterior tenha morrido no meio.
# (o Play come ~3,7 GB em 2 min). Guarda: livre < 6,5 GB ou 10 min → sai do Play. Perfil mínimo depois de entrar na cidade.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cd "$T"
A="$(git -C "$R" log -1 --format=%an)"; E="$(git -C "$R" log -1 --format=%ae)"
cmp -s "$SAVE/jogador.json" "$P/save/jogador.json" || { echo "save diferente no começo: devolvendo"; cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; }
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
livre() { powershell -NoProfile -c "'{0:N2}' -f ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)" | tr ',' '.'; }
reiniciar() {
  powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
  powershell -NoProfile -c "Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe' -ArgumentList '-projectPath','\"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63\"'"
  sleep 30; for i in $(seq 1 60); do rs so_play.cs 20 | grep -q "play=False compilando=False" && break; sleep 10; done; echo "editor pronto $(date +%T) livre=$(livre) GB"; }
guarda() { INI=$(date +%s)
  while [ -e "$1" ]; do l=$(livre)
    if awk "BEGIN{exit !($l<6.5)}" || [ $(( $(date +%s) - INI )) -gt 600 ]; then echo "GUARDA $(date +%T): livre=${l} GB (ou 10 min) → sai do Play" | tee -a "$M/guarda.log"; touch "$1.estourou"; rs parar_play.cs 30 >/dev/null; break; fi
    sleep 5; done; }
for cel in "$@"; do
  [ -e "$M/depois7_${cel}_fotos_log.txt" ] && { echo "$cel já feita"; continue; }
  [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: paro"; break; }
  reiniciar
  S="$M/play6_$cel"; rm -f "$S.estourou"; touch "$S"; guarda "$S" & GP=$!
  rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 20
  for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; [ -e "$S.estourou" ] && break; sleep 5; done
  rs fundo_on.cs 30 >/dev/null
  for i in $(seq 1 20); do [ -e "$S.estourou" ] && break; rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; sleep 8; done
  [ -e "$S.estourou" ] || { sleep 8; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 12; rs db_modo_livre.cs 40 >/dev/null; rs p05_qualidade.cs 30; rs "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_play_leve.cs" 30; rs db_modo_livre.cs 40 >/dev/null; }
  if [ ! -e "$S.estourou" ]; then
    sed "s#@ARG@#depois7|$cel#g" "$RS/p05_fotos7.cs" > "$RS/p05tmp_fotos7.cs"; echo "$cel fotos: $(rs p05tmp_fotos7.cs 60)"
    for i in $(seq 1 60); do sleep 5; [ -e "$M/depois7_${cel}_fotos_log.txt" ] && break; [ -e "$S.estourou" ] && break; done
  fi
  rm -f "$S"; wait $GP 2>/dev/null
  rs parar_play.cs 40 >/dev/null; for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=False" && break; sleep 5; done; rs com_gravar.cs 30 >/dev/null
  sleep 3; cat "$M/depois7_${cel}_fotos_log.txt" 2>/dev/null | tail -n +2
  EV="$R/production/qa/evidence/pedidos_2026-11-23/p05_postes_fios"
  for f in "$EV"/depois7_*.png "$M/depois7_${cel}_fotos_log.txt"; do [ -e "$f" ] || continue
    git -C "$R" ls-files --error-unmatch "$f" >/dev/null 2>&1 && continue
    git -C "$R" add "$f" && git -C "$R" -c user.name="$A" -c user.email="$E" commit -q -m "test(pedidos-23-11): P05 foto de Play $(basename "$f")" -m "Story: P05" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$f" && echo "commit $(basename "$f")"; done
done
md5sum "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
echo "== fim $(date +%T)"
