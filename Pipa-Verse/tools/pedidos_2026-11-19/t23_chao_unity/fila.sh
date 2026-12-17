#!/bin/bash
# 22/11/2026 (T23, 2ª parte): com a trava do Unity JÁ NA MÃO (pega pelo agente), aplica as cópias de novo/ em Assets (Play
# DESLIGADO, trava de código), compila, faz UMA rodada de prova e devolve save e travas. Uso: bash fila.sh <tag>
TAG="${1:-r14}"; R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; W="$T/pedidos_2026-11-19/t23_chao_unity"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
cd "$T"
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
# a trava é pega À MÃO pelo agente antes de rodar este script (REGRAS 23/11 00:10); aqui só confere
grep -q "^T23" "$T/.trava_unity/dono.txt" 2>/dev/null || { echo "SEM A TRAVA DO UNITY NA MÃO — não faço nada"; exit 1; }
echo "$(date +%T) com a trava do Unity"
for i in $(seq 1 60); do r=$(rs so_play.cs 30); echo "$r" | grep -q "play=False" && break; sleep 5; done; echo "estado: $r"
if ! echo "$r" | grep -q "play=False"; then echo "PLAY LIGADO OU EDITOR SEM RESPOSTA — não gravo .cs; solto a trava"; rm "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; exit 1; fi
until mkdir "$T/.trava_codigo" 2>/dev/null; do sleep 10; done
echo "T23 — CorpoLuta/Golpes/PesNoChaoNpc — $(date '+%d/%m %H:%M')" > "$T/.trava_codigo/dono.txt"
# edição PONTUAL (patch), nunca o arquivo inteiro: se outro agente mexeu nas mesmas linhas, o patch falha e nada é gravado
OK=1; for par in "Mundo/CorpoLuta.cs CorpoLuta" "Golpes.cs Golpes" "Avatar/PesNoChaoNpc.cs PesNoChaoNpc"; do set -- $par; patch --dry-run -s --binary "$S/$1" "$W/novo/$2.patch" >/dev/null || { echo "PATCH NÃO ENCAIXA em $1"; OK=0; }; done
if [ $OK = 1 ]; then for par in "Mundo/CorpoLuta.cs CorpoLuta" "Golpes.cs Golpes" "Avatar/PesNoChaoNpc.cs PesNoChaoNpc"; do set -- $par; patch -s --binary --no-backup-if-mismatch "$S/$1" "$W/novo/$2.patch"; done; echo "patches aplicados"; fi
rm "$T/.trava_codigo/dono.txt"; rmdir "$T/.trava_codigo"
if [ $OK != 1 ]; then rm "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; sed -i "/^T23\?$/d" "$T/.fila_unity.txt"; echo "FIM_FILA sem aplicar"; exit 1; fi
rs t21_compilar.cs 60; sleep 5
for i in $(seq 1 60); do r=$(rs so_play.cs 30); echo "$r" | grep -q "compilando=False" && break; sleep 5; done
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; ERR=$(tail -c 400000 "$L" | grep "error CS" | tail -3); echo "compilação: ${ERR:-0 erros}"
if [ -n "$ERR" ]; then echo "ERRO DE COMPILAÇÃO — devolvo os arquivos de antes e não rodo o Play"; for par in "Mundo/CorpoLuta.cs CorpoLuta" "Golpes.cs Golpes" "Avatar/PesNoChaoNpc.cs PesNoChaoNpc"; do set -- $par; patch -R -s --binary --no-backup-if-mismatch "$S/$1" "$W/novo/$2.patch"; done; rs t21_compilar.cs 60; sleep 20; rm "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; sed -i "/^T23\?$/d" "$T/.fila_unity.txt"; echo "FIM_FILA erro"; exit 1; fi
rs t23_tipos.cs 30
bash "$W/rodada.sh" "$TAG" Adolescente > "$W/medidas/${TAG}_rodada.txt" 2>&1
tail -3 "$W/medidas/${TAG}_rodada.txt"
bash "$W/devolver_save.sh"
rm "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" && echo "$(date +%T) trava do Unity solta"; sed -i "/^T23\?$/d" "$T/.fila_unity.txt"; echo "fila agora: $(cat "$T/.fila_unity.txt" | tr -s '\r\n' ' ')"
echo "FIM_FILA $TAG"
