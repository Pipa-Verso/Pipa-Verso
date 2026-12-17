#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P04_PELE_BRACO (teto 12 min de relógio do editor pronto). Pele do braço esquerdo dentro do tronco — correção SÓ dos NPCs.
# Antes de abrir o Unity, com as travas: aplicar9 --x=14 --y=4 → cópias pipa_parado_npc/puxar_linha_npc (+14° no "Left Arm
# Down-Up") e pose_empinar_lados_npc.json (+4° no braço esq. inteiro, no ombro), ClipesPipaNpc.cs, Personagem.Classificar e
# PoseCalculadaGenies usam as cópias quando quem empina é NPC. Originais (clipes, pose, Jogador.cs, DigoNovoVisual) com md5 intacto
# (conferido antes e depois em medidas/b8_md5.txt). Play:
#   1) FOTO do pedido 7 (Manu): criança puxando + pipa presa no mesmo quadro (ponto 6–25 m, projeção e raio conferidos), soltou, voltou.
#   2) ANTES × DEPOIS do mesmo NPC (Vitor): ClipesPipaNpc.Ativo=0 → BASE8A_Vitor (frente e costas a 3 m + zoom); =1 → BASE8_Vitor.
#   3) 4 crianças (Vitor, Manu, Samuel, Mel 2; corpo registrado): CRU8 20 s (clipe puro) + BASE8 24 s (pose de perto, zoom e 3 m).
#   4) PUX8 70 s com enrosco (Vitor, Samuel): a puxada + regressão do pedido 7.
#   5) JOGADOR empinando 30 s (nada mudado nele): só o número (JOG8_resumo.txt).
# Critério (NPC): pele 0 em todos os quadros nos 3 modos e 4 crianças; 0 junta fora da Biomecanica; mesma pipa de volta; 0 presas.
# Não passou → aplicar9 --desfazer. A foto de "braço de asa" é olhada à mão antes de relatar.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P04_PELE_BRACO" || { echo "P04_PELE_BRACO não é o 1º da fila"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — PELE_BRACO — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
U6="$T/../PipaVerse-Unity63/Assets/PipaVerse"
ORIG=("$U6/Resources/AnimacoesJogadorGenies/pipa_parado.anim" "$U6/Resources/AnimacoesJogadorGenies/puxar_linha.anim" "$U6/Resources/pose_empinar_lados.json" "$U6/Scripts/Jogador.cs" "$U6/Scripts/Avatar/DigoNovoVisual.cs")
{ echo "originais antes:"; md5sum "${ORIG[@]}"; } > "$M/b8_md5.txt"
for i in $(seq 1 30); do mkdir .trava_codigo 2>/dev/null && break; sleep 4; done
echo "P07 aplicar9 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
(cd "$P" && PYTHONIOENCODING=utf-8 python aplicar9.py --x=14 --y=4) | tee -a "$M/b8_md5.txt"; rm .trava_codigo/dono.txt; rmdir .trava_codigo
{ echo "originais depois (têm de ser iguais):"; md5sum "${ORIG[@]}"; echo "cópias de NPC:"; md5sum "$U6/Resources/AnimacoesJogadorGenies/"*_npc.anim "$U6/Resources/pose_empinar_lados_npc.json"; } >> "$M/b8_md5.txt"
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
compilar() { for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done; bash rs.sh p07_compilar.cs 30 | res; }
sleep 5; compilar | tee "$M/b8_compilar.txt"
INICIO=$(date +%s); TETO=$((INICIO + 720)); resta() { echo $((TETO - $(date +%s))); }
medir() {   # $1 rótulo, $2 segundos, $3 nome, $4 provocar? (1/0)
  [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo para $1"; return 2; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  sed "s#@ARG@#$1|$2|baixa|-56,-28|$3#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res; }
  for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep 3; done
}
npc() { sed "s#@ARG@#$1#" "$R/p07_npc_clipes.cs" > "$R/p07_npc_clipes_r.cs"; bash rs.sh p07_npc_clipes_r.cs 30 | res | tee -a "$M/b8_md5.txt"; }
if grep -q "erros_console=0" "$M/b8_compilar.txt"; then
  (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
  npc 1; medir "FOTO8_Manu" 90 "Manu" 1
  npc 0; medir "BASE8A_Vitor" 24 "Vitor" 0; npc 1
  for N in Vitor Manu Samuel "Mel 2"; do medir "CRU8_$N" 20 "$N" 0; medir "BASE8_$N" 24 "$N" 0; done
  for N in Vitor Samuel; do medir "PUX8_$N" 70 "$N" 1; done
  rm -f "$M/JOG8_resumo.txt"; sed "s#@ARG@#30#" "$R/p07_jogador_pele.cs" > "$R/p07_jogador_pele_r.cs"; bash rs.sh p07_jogador_pele_r.cs 60 | res
  for i in $(seq 1 25); do [ -e "$M/JOG8_resumo.txt" ] && break; sleep 3; done
  touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  (cd "$P" && bash save.sh devolver)
fi
{ PYTHONIOENCODING=utf-8 python "$P/braco_tabela.py" "$M"; echo "-- jogador (nada mudado nele):"; cat "$M/JOG8_resumo.txt" 2>/dev/null | head -3; } | tee "$M/b8_tabela.txt"
if ! grep -q "^BRACO PASSOU" "$M/b8_tabela.txt"; then
  for i in $(seq 1 30); do mkdir .trava_codigo 2>/dev/null && break; sleep 4; done
  echo "P07 desfaz aplicar9 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
  (cd "$P" && PYTHONIOENCODING=utf-8 python aplicar9.py --desfazer) | tee -a "$M/b8_tabela.txt"; rm .trava_codigo/dono.txt; rmdir .trava_codigo
  compilar >> "$M/b8_tabela.txt"; echo "BRAÇO NÃO PASSOU: aplicar9 DESFEITO" | tee -a "$M/b8_tabela.txt"
fi
{ echo "originais no fim:"; md5sum "${ORIG[@]}"; } >> "$M/b8_md5.txt"
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_empinar_lados_npc.json PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_empinar_lados_npc.json.meta PipaVerse-Unity63/Assets/PipaVerse/Scripts/ClipesPipaNpc.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/ClipesPipaNpc.cs.meta PipaVerse-Unity63/Assets/PipaVerse/Scripts/Personagem.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/PoseCalculadaGenies.cs 2>/dev/null
git add "$M"/CRU8_* "$M"/BASE8* "$M"/PUX8_* "$M"/FOTO8_* "$M"/JOG8_* "$M"/b8_* "$P/antes" tools/ue/rs/p07_*.cs production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/*8* 2>/dev/null
R8=$(grep -q "^BRACO PASSOU" "$M/b8_tabela.txt" && echo "PASSOU: pele 0 em todos os quadros, fica aplicado" || echo "NÃO passou: aplicar9 desfeito")
FT=$(ls production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/FOTO8_*puxando_perto* 2>/dev/null | wc -l)
PQ=$(grep -c "^| .* | [1-9][0-9]* | [0-9.]* mm | [0-9]* |" "$M/b8_tabela.txt" 2>/dev/null)
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(npc): vaga P04_PELE_BRACO — resultado: $R8; linhas da tabela com pele dentro: $PQ; fotos puxando+pipa presa salvas: $FT

Task: P04_PELE_BRACO / BUG-PELE-PUXADA

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P04_PELE_BRACO')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "FIM_B8 tempo $(( $(date +%s) - INICIO )) s"
