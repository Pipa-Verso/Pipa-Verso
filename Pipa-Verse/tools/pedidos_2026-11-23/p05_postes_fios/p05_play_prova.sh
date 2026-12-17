#!/bin/bash
# P05 (24/11) — PROVA depois de gerar (ou de acertar a marca): UM Play curto (≤ 5 min) entrando pela Abertura. Quem chama tem a trava.
# Prova: (1) Console/Editor.log "[Cidade] Play pelo núcleo gerado (cidade em pedaços)" (PlayCidade.cs:86) e PlayCidade.Descricao
# "cidade em pedaços" (PlayCidade.cs:54); (2) cenas carregadas = núcleo ReeloCity + Perto_*/Medio_*; (3) memória do processo PARADO na
# Vila (Poste_03, célula 0_0) e na praça (Poste_rua_003, 13_2): working set por dentro (p05_prova.cs), privado/WS por fora (Get-Process)
# e a série do p10_mem.cs (30 s); (4) fotos de perto do poste e na visão do jogador (p05_fotos_prova.cs).
# Guarda: livre < 6,5 GB ou 5 min → sai do Play. Save do Eduardo copiado antes e devolvido depois (cmp); QualitySettings restaurado.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; LOGU="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
cd "$T"; [ -d "$T/.trava_unity" ] || { echo "sem trava"; exit 3; }; [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
cmp -s "$SAVE/jogador.json" "$P/save/jogador.json" || { echo "save do Eduardo diferente da cópia: paro"; exit 3; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -3; }
rsa() { sed "s#@ARG@#$2#g" "$RS/$1" > "$RS/p05tmp_$1"; rs "p05tmp_$1" "${3:-60}"; }
livre() { powershell -NoProfile -c "'{0:N2}' -f ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)" | tr ',' '.'; }
fora() { powershell -NoProfile -c "\$p=Get-Process Unity | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; 'privado {0:N0} MB, working set {1:N0} MB' -f (\$p.PrivateMemorySize64/1MB), (\$p.WorkingSet64/1MB)"; }
rs so_play.cs 30 | grep -q "play=False compilando=False" || { echo "editor não está pronto"; exit 4; }
echo "estado antes do Play: $(rs p05_estado_cidade.cs 30)"
L0=$(wc -l < "$LOGU"); S="$M/play_prova"; rm -f "$S.estourou"; touch "$S"; INI=$(date +%s)
( while [ -e "$S" ]; do l=$(livre); if awk "BEGIN{exit !($l<6.5)}" || [ $(( $(date +%s) - INI )) -gt 300 ]; then echo "GUARDA $(date +%T) livre=$l GB" | tee -a "$M/guarda.log"; touch "$S.estourou"; rs parar_play.cs 30 >/dev/null; break; fi; sleep 5; done ) & GP=$!
rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 20
for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; [ -e "$S.estourou" ] && break; sleep 5; done
echo "Console: $(tail -n +$L0 "$LOGU" | grep -o '\[Cidade\] [^|]*' | head -2)"
rs fundo_on.cs 30 >/dev/null
for i in $(seq 1 20); do [ -e "$S.estourou" ] && break; rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; sleep 8; done
[ -e "$S.estourou" ] || { sleep 8; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 12; rs db_modo_livre.cs 40 >/dev/null; rs p05_qualidade.cs 30 >/dev/null; }
for cel in 0_0 13_2; do [ -e "$S.estourou" ] && break
  rm -f "$M/prova_${cel}_fotos_log.txt"; echo "$cel fotos: $(rsa p05_fotos_prova.cs "prova|$cel")"
  for i in $(seq 1 40); do sleep 3; [ -e "$M/prova_${cel}_fotos_log.txt" ] && break; [ -e "$S.estourou" ] && break; done
  sleep 10   # parado no lugar da última foto
  echo "$cel por dentro: $(rsa p05_prova.cs "parado_$cel")"; echo "$cel por fora: $(fora) | livre $(livre) GB"
  rsa p10_mem.cs "p05_prova_${cel}|30|5|play" >/dev/null; sleep 32
done
rm -f "$S"; wait $GP 2>/dev/null
rs parar_play.cs 40 >/dev/null; for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=False" && break; sleep 5; done; rs com_gravar.cs 30 >/dev/null
cat "$M"/prova_*_fotos_log.txt 2>/dev/null | grep "^foto"
cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; echo "== fim $(date +%T) (fotos em production/qa/evidence/pedidos_2026-11-23/p05_postes_fios/prova_*.png)"
