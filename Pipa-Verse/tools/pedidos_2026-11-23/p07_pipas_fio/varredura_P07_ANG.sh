#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# P07_ANG (≤ 8 min de Unity, 1 setor: Pracinha da Vila). Rodar SÓ quando P07_ANG for a 1ª linha da fila, trava livre, sem
# tools/.PARAR_MEMORIA e ≥ 8 GB livres. NÃO fecha a vaga antes do critério: num Play só, varre o ângulo da abertura do braço
# (AbrirBracoPuxando.Graus) 25 → 30 → 35 → 40°, com 2 enroscos provocados perto do jogador em cada ângulo, e para no primeiro que der
# roupa manga×tronco (voltas, sem a costura) ≤ 1 mm em TODOS os quadros com pele×pele e mão×carretel em 0,0. Cada ângulo grava
# medidas/V<ang>_resumo.txt (com o teste em REPOUSO da peça e quantos corpos usam a peça) e as fotos (zoom em 1ª pessoa a ~0,9 m).
# No fim: grava o ângulo escolhido como padrão em AbrirBracoPuxando.cs (só fora do Play, com a trava de código), compila 0 erros,
# devolve o save (cmp), QualitySettings, fecha o Unity, commita, solta a trava e apaga a linha P07_ANG.
set -e
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T"
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P07_ANG" || { echo "P07_ANG não é o 1º da fila"; exit 1; }
mkdir .trava_unity && echo "P07 — ângulo — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
powershell -NoProfile -Command "if (-not (Get-Process Unity -ErrorAction SilentlyContinue)) { Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11' }"
sleep 5; until bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False'; do sleep 15; done
(cd "$P" && bash save.sh guardar)
bash "$P/guarda_livre.sh" &
bash rs.sh play_on.cs 30 | res
until bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True'; do sleep 8; done
for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 10; done
until bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]'; do sleep 10; done
bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
for i in $(seq 1 40); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 10; done
ESCOLHIDO=""
for ANG in 25 30 35 40; do
  [ -e "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA no meio"; break; }
  grep -qs GUARDA "$M/guarda_livre.log" && { echo "guarda de memória parou o Play"; break; }
  rm -f "$M/V${ANG}_resumo.txt"
  sed "s#@ARG@#$ANG#" "$R/p07_angulo.cs" > "$R/p07_angulo_r.cs"; bash rs.sh p07_angulo_r.cs 30 | res
  sed "s#@ARG@#V$ANG|40|baixa|-56,-28#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 20); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o"; echo "$o" | grep -q rodando && break; sleep 8; done
  sleep 6; sed "s#@ARG@#2#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
  until [ -e "$M/V${ANG}_resumo.txt" ] || grep -qs GUARDA "$M/guarda_livre.log"; do sleep 8; done
  ROUPA=$(grep -o "pior profundidade [0-9,]* mm" "$M/V${ANG}_resumo.txt" | grep -o "[0-9,]*" | tr ',' '.')
  PELE=$(grep -o "só pele×pele (corpo) = [0-9,]* mm" "$M/V${ANG}_resumo.txt" | grep -o "[0-9,]*" | tr ',' '.')
  MAO=$(grep -o "mão dentro do carretel (malha, pior) = [0-9,]* mm" "$M/V${ANG}_resumo.txt" | grep -o "[0-9,]*$" | tr ',' '.')
  AMOS=$(grep -o "[0-9]* amostras" "$M/V${ANG}_resumo.txt" | head -1)
  echo "ÂNGULO $ANG°: roupa ${ROUPA:-?} mm | pele ${PELE:-?} mm | mão×carretel ${MAO:-?} mm | $AMOS" | tee -a "$M/varredura.txt"
  if [ -n "$ROUPA" ] && [ "${AMOS%% *}" -gt 0 ] && awk "BEGIN{exit !($ROUPA <= 1.0 && ${PELE:-9} <= 0.05 && ${MAO:-9} <= 0.05)}"; then ESCOLHIDO=$ANG; break; fi
done
touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
until bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False'; do sleep 5; done
(cd "$P" && bash save.sh devolver)
if [ -n "$ESCOLHIDO" ]; then
  mkdir .trava_codigo && echo "P07 ângulo $ESCOLHIDO — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
  F="$T/../PipaVerse-Unity63/Assets/PipaVerse/Scripts/AbrirBracoPuxando.cs"; cp -p "$F" "$P/antes/AbrirBracoPuxando_antes_ang_$(date +%Y-%m-%d_%H%M).cs"
  sed -i "s/public static float Graus = [0-9.]*f;/public static float Graus = ${ESCOLHIDO}f;   \/\/ 24\/11 varredura no Play: 1º ângulo com roupa ≤ 1 mm/" "$F"
  rm .trava_codigo/dono.txt; rmdir .trava_codigo
  until bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False'; do sleep 10; done
  bash rs.sh p07_compilar.cs 30 | res | tee "$M/varredura_compilar.txt"
  echo "ESCOLHIDO $ESCOLHIDO° gravado como padrão" | tee -a "$M/varredura.txt"
else
  echo "NENHUM ângulo até 40° deu roupa ≤ 1 mm: o padrão NÃO mudou; ver o teste em REPOUSO nos V*_resumo.txt" | tee -a "$M/varredura.txt"
fi
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F || true
git add PipaVerse-Unity63/Assets/PipaVerse/Scripts/AbrirBracoPuxando.cs "$P" production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio 2>/dev/null || true
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): P07 varredura do ângulo do braço na puxada (roupa manga x tronco)

Task: P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" || true
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null || true
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_ANG')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
cat "$M/varredura.txt"
