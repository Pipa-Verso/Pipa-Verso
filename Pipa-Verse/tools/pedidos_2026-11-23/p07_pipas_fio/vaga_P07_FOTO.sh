#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P07_FOTO (≤ 5 min de relógio do editor pronto). Só a foto do pedido 7: um enrosco provocado (Manu), o jogador vai a um ponto
# DE LADO da linha criança → gancho, a 6–10 m (p07_medir modo FOTO: pontos calculados com a mão e o gancho dentro do campo de visão
# e sem cenário no raio do olho até cada um), primeira pessoa (a câmera do jogador), mira no meio entre a mão e o gancho; antes de
# salvar confere na câmera de verdade a projeção dos dois (dentro do quadro com 4% de folga) e o raio da câmera até cada um; se não
# enquadra, vai ao próximo ponto. Fotos: puxando_perto_1 e _2, soltou, voltou (a mesma pipa_id de volta ao ar). Se a Manu não der
# foto enquadrada, tenta o Vitor. Nada de pele nem roupa.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P07_FOTO" || { echo "P07_FOTO não é o 1º da fila"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — FOTO — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
sleep 5; for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
bash rs.sh p07_compilar.cs 30 | res | tee "$M/foto_compilar.txt"
if grep -q "erros_console=0" "$M/foto_compilar.txt"; then
  (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
  for N in Manu Vitor; do
    rm -f "$M/FOTO_${N}_resumo.txt" "$M/FOTO_${N}_erro.txt"
    sed "s#@ARG@#FOTO_$N|100|baixa|-56,-28#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
    for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
    sleep 5; sed "s#@ARG@#1|$N#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
    for i in $(seq 1 45); do [ -e "$M/FOTO_${N}_resumo.txt" ] || [ -e "$M/FOTO_${N}_erro.txt" ] && break; sleep 3; done
    grep -q "foto FOTO_${N}_puxando_perto_" "$M/FOTO_${N}_resumo.txt" 2>/dev/null && grep -q "VOLTOU A EMPINAR" "$M/FOTO_${N}_resumo.txt" && break
  done
  touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  (cd "$P" && bash save.sh devolver)
fi
grep -hE "ENROSCOU|VOLTOU|foto |enquadramento|ponto de foto|não enquadra|nenhum ponto|soltou do fio|presas agora|pontos de foto" "$M"/FOTO_*_resumo.txt 2>/dev/null | cut -c1-260 | tee "$M/foto_resumo.txt"
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add "$P/vaga_P07_FOTO.sh" "$M"/FOTO_* "$M/foto_resumo.txt" "$M/foto_compilar.txt" tools/ue/rs/p07_medir.cs production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/FOTO_* 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): vaga P07_FOTO — criança puxando e pipa presa no mesmo quadro, soltou, mesma pipa de volta

Task: P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_FOTO')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo FIM_FOTO
