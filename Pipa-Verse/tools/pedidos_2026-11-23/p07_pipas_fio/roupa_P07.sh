#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# P07_ROUPA (≤ 10 min de relógio; para sozinho no teto). Rodar SÓ com P07_ROUPA na 1ª linha da fila, trava livre, sem .PARAR_MEMORIA.
#  A) puxada do fio sobre o clipe pipa_parado, SEM os toques de puxada (Rival.PuxarParado = true; aplicar6.py) — a pose de empinar
#     parada da mesma criança deu 0,0 mm de roupa;
#  B) se A não passar e houver tempo: a puxada COM os toques, só para o diagnóstico da axila (índices, ossos, pesos, giro do braço).
# Critério: roupa (voltas, sem a costura) ≤ 1 mm em TODOS os quadros, pele×pele 0,0, mão×carretel 0,0, ≥ 1 amostra.
# Passou A → fica aplicado. Não passou → volta o Rival de antes do aplicar6 (nada que não provou fica no jogo).
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
INICIO=$(date +%s); TETO=$((INICIO + 600)); res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
resta() { echo $((TETO - $(date +%s))); }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P07_ROUPA" || { echo "P07_ROUPA não é o 1º da fila"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — roupa — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
ANTES6=""
if ! grep -q "PuxarParado" ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs; then
  mkdir .trava_codigo && echo "P07 aplicar6 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
  (cd "$P" && python aplicar6.py); ANTES6=$(ls -t "$P"/antes/Rival_antes_aplicar6_*.cs | head -1); rm .trava_codigo/dono.txt; rmdir .trava_codigo
fi
powershell -NoProfile -Command "if (-not (Get-Process Unity -ErrorAction SilentlyContinue)) { Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11' }"
sleep 5; for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 10; done
bash rs.sh p07_compilar.cs 30 | res | tee "$M/roupa_compilar.txt" | grep -q "erros_console=0" || echo "AVISO: erros no console ao abrir (ver roupa_compilar.txt)"
(cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
bash rs.sh play_on.cs 30 | res
for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 6; done
for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 8; done
for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 8; done
bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
for i in $(seq 1 30); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 8; done
rodada() {   # $1 rótulo, $2 modo (true/false)
  [ "$(resta)" -lt 150 ] && { echo "teto: sem tempo para $1"; return 2; }
  grep -qs GUARDA "$M/guarda_livre.log" && { echo "guarda parou o Play"; return 2; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  sed "s#@ARG@#$2#" "$R/p07_modo.cs" > "$R/p07_modo_r.cs"; bash rs.sh p07_modo_r.cs 30 | res
  sed "s#@ARG@#$1|40|baixa|-56,-28#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 10); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | grep -q rodando && break; sleep 6; done
  sleep 6; sed "s#@ARG@#2#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
  for i in $(seq 1 25); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep 5; done
  [ -e "$M/$1_erro.txt" ] && { echo "ERRO de script em $1:"; head -3 "$M/$1_erro.txt"; return 3; }
  [ -e "$M/$1_resumo.txt" ] || { echo "$1 sem resumo (tempo)"; return 3; }
  ROUPA=$(grep -o "pior profundidade [0-9,]* mm" "$M/$1_resumo.txt" | grep -o "[0-9,]*" | tr ',' '.')
  PELE=$(grep -o "só pele×pele (corpo) = [0-9,]* mm" "$M/$1_resumo.txt" | grep -o "= [0-9,]*" | tr -d '= ' | tr ',' '.')
  MAO=$(grep -o "mão dentro do carretel (malha, pior) = [0-9,]* mm" "$M/$1_resumo.txt" | grep -o "= [0-9,]*" | tr -d '= ' | tr ',' '.')
  AMOS=$(grep -o "[0-9]* amostras" "$M/$1_resumo.txt" | head -1 | grep -o "^[0-9]*")
  echo "$1: roupa ${ROUPA:-?} mm | pele ${PELE:-?} mm | mão×carretel ${MAO:-?} mm | ${AMOS:-0} amostras" | tee -a "$M/roupa.txt"
  [ "${AMOS:-0}" -gt 0 ] && awk "BEGIN{exit !(${ROUPA:-99} <= 1.0 && ${PELE:-99} <= 0.05 && ${MAO:-99} <= 0.05)}"
}
PASSOU=""
rodada R_parado true && PASSOU=parado
[ -z "$PASSOU" ] && rodada R_toques false
touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
(cd "$P" && bash save.sh devolver)
if [ -z "$PASSOU" ] && [ -n "$ANTES6" ]; then
  mkdir .trava_codigo && echo "P07 desfaz aplicar6 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
  cp "$ANTES6" ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs; rm .trava_codigo/dono.txt; rmdir .trava_codigo
  for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
  echo "NÃO passou: Rival voltou ao de antes do aplicar6" | tee -a "$M/roupa.txt"
else echo "PASSOU: $PASSOU (aplicado)" | tee -a "$M/roupa.txt"; fi
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add PipaVerse-Unity63/Assets/PipaVerse/Scripts/Rival.cs "$P" production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): P07_ROUPA — puxada do fio parada x com toques (roupa manga x tronco)

Task: P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_ROUPA')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "tempo usado: $(( $(date +%s) - INICIO )) s"; cat "$M/roupa.txt"
