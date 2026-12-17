#!/bin/bash
# t36 FASE A: espera a vez na fila + trava livre, aplica os 4 .cs, compila, confere 0 error CS (desfaz se quebrar), solta a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; D="$T/agentes_12-11/t36_resolucao"; Q="$T/agentes_12-11/fila_trava.txt"
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; L="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$T"
while true; do p=$(head -1 "$Q" | tr -d '\r '); if [ "$p" = "t36" ] && mkdir .trava_unity 2>/dev/null; then break; fi; sleep 2; done
echo "t36 resolucao $(date) (FASE A: aplicar 4 .cs + compilar, sem Play)" > .trava_unity/dono.txt; sed -i '1d' "$Q"; echo "PEGUEI $(date)"
soltar() { rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "SOLTEI $(date)"; }
r=$(bash rs.sh so_play.cs 50); echo "so_play: $r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* ]] || { echo "NAO APLIQUEI (editor em Play/sem resposta)"; soltar; exit 1; }
mkdir -p "$D/aplicado_antes"
for par in "Demo/QualidadeAuto.cs" "Mundo/PerfilGrafico.cs" "JogoDemo.cs" "Demo/MenuInicial.cs"; do cp "$S/$par" "$D/aplicado_antes/"; done
n0=$(wc -l < "$L")
out=$(bash "$D/aplicar.sh" 2>&1); echo "$out"
if echo "$out" | grep -q "FALHOU\|TRAVA\|NAO"; then
  for par in "Demo/QualidadeAuto.cs" "Mundo/PerfilGrafico.cs" "JogoDemo.cs" "Demo/MenuInicial.cs"; do cp "$D/aplicado_antes/$(basename $par)" "$S/$par"; done
  echo "DESFEITO (aplicar falhou)"; soltar; exit 2; fi
for i in $(seq 1 30); do e=$(bash rs.sh estado.cs 120 | grep -o 'compilando=[A-Za-z]*'); echo "$e"; [ "$e" = "compilando=False" ] && break; sleep 5; done
sleep 5; for i in $(seq 1 20); do e=$(bash rs.sh so_play.cs 50 | grep -o 'compilando=[A-Za-z]*'); [ "$e" = "compilando=False" ] && break; sleep 5; done
todos=$(tail -n +$n0 "$L" | grep "error CS" | grep -v "tools/ue/rs" | sort -u); [ -n "$todos" ] && { echo "error CS no log (todos):"; echo "$todos"; }; erros=$(echo "$todos" | grep -E "QualidadeAuto|PerfilGrafico|JogoDemo|MenuInicial")
if [ -n "$erros" ]; then echo "ERROS:"; echo "$erros"
  for par in "Demo/QualidadeAuto.cs" "Mundo/PerfilGrafico.cs" "JogoDemo.cs" "Demo/MenuInicial.cs"; do cp "$D/aplicado_antes/$(basename $par)" "$S/$par"; done
  bash rs.sh estado.cs 120 >/dev/null; echo "DESFEITO (erro de compilação)"; soltar; exit 3; fi
echo "APLICADO $(date +%H:%M) — 0 error CS" | tee -a "$D/relatorio.md"
soltar
