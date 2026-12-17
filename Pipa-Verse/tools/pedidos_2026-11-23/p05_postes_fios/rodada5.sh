#!/bin/bash
# P05 (24/11): fotos no Play, UMA CÉLULA POR ENTRADA, com guarda de memória a cada 5 s:
# sai do Play se a memória LIVRE do PC cair a 6,5 GB (regra de 24/11) ou a rodada passar de 10 min; perfil mínimo. Célula que estoura vai para a foto no EDITOR.
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
cd "$T"; mkdir -p "$M"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
mem() { powershell -NoProfile -c "\$u=(Get-Process Unity -EA SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).WorkingSet64/1GB; \$l=(Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB; '{0:N2} {1:N2}' -f \$u,\$l" | tr ',' '.'; }
guarda() {   # $1 = arquivo de sinal; roda até o arquivo sumir. Regra 24/11: memória LIVRE do PC < 6,5 GB, ou rodada > 10 min
  INI=$(date +%s)
  while [ -e "$1" ]; do read u l <<< "$(mem)"
    if awk "BEGIN{exit !($l<6.5)}" || [ $(( $(date +%s) - INI )) -gt 600 ]; then echo "GUARDA $(date +%T): Unity=${u} GB livre=${l} GB (ou 10 min) → sai do Play" | tee -a "$M/guarda.log"; touch "$1.estourou"; rs parar_play.cs 30 >/dev/null; break; fi
    sleep 5; done; }
for linha in $(cut -d' ' -f1 "$P/celulas_fotos.txt"); do
  cel="$linha"; [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: paro"; break; }
  [ -e "$M/depois5_${cel}_fotos_log.txt" ] && { echo "$cel já feita"; continue; }
  read u l <<< "$(mem)"; echo "== $(date +%T) célula $cel | Unity=$u GB livre=$l GB"
  if awk "BEGIN{exit !($l<8.0)}"; then echo "livre abaixo de 8 GB antes de entrar: reiniciar o editor"; echo "$cel" >> "$M/precisa_reiniciar.txt"; break; fi
  S="$M/play_$cel"; touch "$S"; guarda "$S" & GP=$!
  rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 20
  for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=True" && break; [ -e "$S.estourou" ] && break; sleep 5; done
  rs fundo_on.cs 30 >/dev/null; rs p05_qualidade.cs 30
  for i in $(seq 1 20); do [ -e "$S.estourou" ] && break; r=$(rs db_entrar_cidade.cs 40); echo "$r" | grep -q "jogo=True" && break; sleep 8; done
  [ -e "$S.estourou" ] || { sleep 10; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 15; rs db_modo_livre.cs 40 >/dev/null; sleep 5; rs db_modo_livre.cs 40 >/dev/null; }
  if [ ! -e "$S.estourou" ]; then
    sed "s#@ARG@#depois5|$cel#g" "$RS/p05_fotos5.cs" > "$RS/p05tmp_fotos5.cs"; echo "fotos: $(rs p05tmp_fotos5.cs 60)"
    for i in $(seq 1 60); do sleep 5; [ -e "$M/depois5_${cel}_fotos_log.txt" ] && break; [ -e "$S.estourou" ] && break; done
  fi
  rm -f "$S"; wait $GP 2>/dev/null
  [ -e "$S.estourou" ] && echo "$cel" >> "$M/celulas_para_editor.txt"
  rs parar_play.cs 40 >/dev/null; for i in $(seq 1 20); do r=$(rs so_play.cs 20); echo "$r" | grep -q "play=False" && break; sleep 5; done; rs com_gravar.cs 30 >/dev/null
  cat "$M/depois5_${cel}_fotos_log.txt" 2>/dev/null | tail -n +2
done
md5sum "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cp -p "$P/save/jogador.json.bak" "$SAVE/jogador.json.bak" 2>/dev/null; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
echo "== fim $(date +%T)"
