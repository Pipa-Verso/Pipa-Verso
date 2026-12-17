#!/bin/bash
# P01 24/11/2026 — V4, PASSO 0 (antes de qualquer correção, código da V3 como está no disco): grava os dados que faltam (B1 quadro a quadro na plataforma −x; origem/rotação da rampa × bike, giroVis, rH e o ponto mais fundo no bowl W+Shift+Espaço)
# Setor: só a pista de skate da Praça — Perto_13_1 (x 650–700, z 50–100), com a borda em Perto_12_1 (plataforma) e Perto_13_2 (bowl
# norte). O Play nasce na Vila: rodada.sh chama p01_ir_pista.cs (teleporta para a pista, nível 0 do streaming, sem multidão/trânsito) e
# espera as células da Vila saírem antes do 1º teste.
#  (a) cada teste grava medidas/final8_<caso>_log.txt + _quadros.csv + fotos no fim dele;
#  (b) RETOMADA: rodar de novo pula todo caso com "fim: ok" no log (bloco e caso);
#  (c) commit por caminho (sem push) ao fim de cada bloco: medidas/final8_* e as folhas *_SEQUENCIA.jpg do bloco;
#  (d) no começo: devolve o save do Eduardo (md5 5e2f…) e o QualitySettings.asset, caso a rodada anterior tenha morrido no meio.
# Guarda: vigia a memória LIVRE do PC a cada 5 s; a 6,5 GB sai do Play e para (reiniciar = rodar de novo, retoma).
# Blocos de 11–14 casos (≈ 7–9 min, < 10 min); o editor é reiniciado entre os blocos.
# Uso (com tools/.trava_unity e tools/.trava_codigo na mão, P01 1º da fila, correção já aplicada fora do Play): bash rodada_setor.sh
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; P="$T/pedidos_2026-11-23/p01_skate_rampa"; M="$P/medidas"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; MD5_SAVE=5e2f9d401ff689a8586e90df1911060b
EV="production/qa/evidence/pedidos_2026-11-23/p01_skate_rampa"
cd "$R"
rs() { timeout $(( ${2:-60} + 40 )) bash "$T/rs.sh" "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"' | head -1; }
livreGB() { powershell -c "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr -d '\r' | tr ',' '.'; }
abaixo() { awk -v a="$1" -v b="$2" 'BEGIN{exit !(a < b)}'; }
restaurar() {
  if [ "$(md5sum < "$SAVE" | cut -c1-32)" != "$MD5_SAVE" ]; then cp "$P/save/jogador_eduardo.json" "$SAVE"; echo "$(date +%T) save devolvido"; fi
  cmp -s "$SAVE" "$P/save/jogador_eduardo.json" && echo "$(date +%T) save ok (cmp)" || { echo "SAVE DIFERENTE — parei"; exit 4; }
  git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset 2>/dev/null; echo "$(date +%T) QualitySettings devolvido"
}
reiniciar_editor() {
  rs parar_play.cs 30; sleep 5
  powershell -c "\$p=Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { \$_.MainWindowTitle -match 'PipaVerse-Unity63' }; if(\$p){\$p.CloseMainWindow() | Out-Null; \$t=0; while((Get-Process -Id \$p.Id -ErrorAction SilentlyContinue) -and \$t -lt 120){Start-Sleep 3; \$t+=3}}"
  ("C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -projectPath "$R/PipaVerse-Unity63" > /dev/null 2>&1 &)
  sleep 60; for i in $(seq 1 30); do rs so_play.cs 20 | grep -q "compilando=False" && return 0; sleep 10; done
}
restaurar
for bloco in "$P"/testes_v4pre_bloco*.txt; do
  b=$(basename "$bloco" .txt)
  # bloco já todo medido? (retomada)
  falta=0; while read -r caso; do [ -z "$caso" ] && continue
    n="v4pre_$(echo $caso | awk '{print $1"_"$2"_"$3$4"_"$6"_"$7"_"$8}' | sed 's/Skate_//; s/\./p/g')"
    grep -q "^fim: ok" "$M/${n}_log.txt" 2>/dev/null || falta=$((falta+1)); done < "$bloco"
  [ $falta -eq 0 ] && { echo "$(date +%T) $b: já medido, pulei"; continue; }
  [ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA antes de $b: parei"; exit 2; }
  L=$(livreGB); abaixo "$L" 8 && { echo "livre ${L} GB < 8 antes de $b: parei"; exit 3; }
  echo "$(date +%T) $b: $falta caso(s) a medir; livre ${L} GB"
  mapfile -t LISTA < <(grep -v '^#' "$bloco")
  bash "$P/rodada.sh" v4pre "${LISTA[@]}" >> "$M/rodada_v4pre.txt" 2>&1 &
  RP=$!
  # guarda: memória livre a cada 5 s; a 6,5 GB sai do Play e encerra SÓ a rodada que este script abriu (PID $RP e filhos dele)
  while kill -0 $RP 2>/dev/null; do
    L=$(livreGB)
    if abaixo "$L" 6.5 || [ -f "$T/.PARAR_MEMORIA" ]; then
      echo "$(date +%T) GUARDA: livre ${L} GB — saindo do Play"; rs parar_play.cs 30
      pkill -P $RP 2>/dev/null; kill $RP 2>/dev/null; restaurar; exit 5
    fi
    sleep 5
  done
  python "$P/folhas.py" "v4pre_" > /dev/null 2>&1
  git add -- "$M"/v4pre_* "$M/rodada_v4pre.txt" $EV/v4pre_*_SEQUENCIA.jpg 2>/dev/null
  git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(p01): V4 gravação $b — medidas por quadro e sequências da pista de skate

Story: P01 (pedidos 23/11)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "$M" $EV 2>/dev/null && echo "$(date +%T) $b: commit $(git log --oneline -1 | cut -c1-9)"
  restaurar
  # V2 (teto 45 min): só sai do Play entre os blocos; reinicia o editor só se a memória livre cair abaixo de 10 GB
  L=$(livreGB); if abaixo "$L" 10; then reiniciar_editor; else rs parar_play.cs 30; sleep 5; fi
done
rs parar_play.cs 30; restaurar
echo "$(date +%T) fim da V4 (gravação)"
