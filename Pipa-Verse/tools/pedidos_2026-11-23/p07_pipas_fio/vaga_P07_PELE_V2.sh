#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P07_PELE_V2 (teto 12 min de relógio do editor pronto).
# Rodada 4 (sem mudança nenhuma), Vitor e Manu, cada quadro mede pele×tronco e manga×tronco (voltas, sem a costura) e diz o clipe:
#   CRU4  20 s: pose calculada DESLIGADA na criança (EmpinarComoJogador + PoseCalculadaGenies), só o clipe do Animator
#               (pipa_parado/puxar_linha — mesmas curvas de braço) — o que se vê longe e na entrada da pose; ≥ 150 quadros;
#   BASE4 20 s: empinando com a pose do jogo; zoom da axila de lado e de frente;
#   PUX4 130 s: enrosco provocado; puxa do fio; espera a MESMA pipa_id voltar ao ar até 120 s (também se cair e for buscar).
# Se a pele entrar em qualquer quadro (CRU4/BASE4/PUX4): aplicar8b (braço esq. +5° no músculo dos 2 clipes de empinar), reimporta,
# Play de novo: rodada 5 (CRU5 20 s, BASE5 15 s, PUX5 45 s nas duas crianças). Pele 0 em todos os quadros → fica; senão desfaz.
# Roupa: fora desta vaga (remodelagem da manga com o P11). Só GRAVA, para o P11, o .obj do PIOR quadro de cada peça com a pele do
# mesmo quadro (p07_medir: <rot>_PIOR_<peça>_quadro.obj + _PELE_<malha>.obj) — camiseta 9e0747 do Vitor em BASE4 e PUX4.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P07_PELE_V2" || { echo "P07_PELE_V2 não é o 1º da fila"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — V2 — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
compilar() { for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done; bash rs.sh p07_compilar.cs 30 | res; }
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
sleep 5; compilar | tee "$M/v2_compilar.txt"
INICIO=$(date +%s); TETO=$((INICIO + 720)); resta() { echo $((TETO - $(date +%s))); }
medir() {   # $1 rótulo, $2 segundos, $3 nome, $4 provocar? (1/0)
  [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo para $1"; return 2; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  sed "s#@ARG@#$1|$2|baixa|-56,-28|$3#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res; }
  for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep 3; done
}
nq() { local c; c=$(grep -c "PELE voltas:" "$M/$1_resumo.txt" 2>/dev/null); echo "${c:-0}"; }
play_cidade() {
  (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
}
sair_play() {
  touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  (cd "$P" && bash save.sh devolver)
}
gancho() {   # $1 = k
  G=$(grep -ho 'gancho=([^)]*)' "$M"/PUX$1*_resumo.txt 2>/dev/null | sed 's/gancho=(//; s/)//; s/ //g' | paste -sd';')
  [ -n "$G" ] && { sed "s#@ARG@#$G#" "$R/p07_fio_visivel.cs" > "$R/p07_fio_visivel_r.cs"; bash rs.sh p07_fio_visivel_r.cs 120 | res | tee "$M/v2_regressao_fio_$1.txt"; }
}
APLICOU=0
if grep -q "erros_console=0" "$M/v2_compilar.txt"; then
  play_cidade
  for N in Vitor Manu; do
    medir "CRU4_$N" 20 "$N" 0; medir "BASE4_$N" 20 "$N" 0; medir "PUX4_$N" 130 "$N" 1
    if [ "$(nq PUX4_$N)" -lt 150 ] && [ "$(resta)" -gt 330 ]; then medir "PUX4b_$N" 60 "$N" 1; fi
  done
  gancho 4; sair_play
  python "$P/v2_tabela.py" "$M" 4 | tee "$M/v2_tabela_4.txt"
  { echo "-- para o P11: .obj do PIOR quadro da camiseta 9e0747 do Vitor (com a pele do mesmo quadro):"
    for f in "$M"/BASE4_Vitor_PIOR_WardrobeGear_9e0747* "$M"/PUX4*_Vitor_PIOR_WardrobeGear_9e0747*; do [ -e "$f" ] && echo "  $(basename "$f") $(head -1 "$f" | grep -o 'prof=[^ ]*')"; done; } | tee -a "$M/v2_tabela_4.txt"
  if grep -q "^PELE NÃO PASSOU" "$M/v2_tabela_4.txt" && grep -qE "\| [1-9][0-9]* \| [0-9.]+ mm \| [0-9]+ \| [0-9.]+ mm \|$" "$M/v2_tabela_4.txt" && [ "$(resta)" -gt 260 ]; then
    echo "pele entrou na rodada 4: aplicar8b (braço esq. +5° no clipe de empinar)"
    (cd "$P" && python aplicar8b.py) | tee -a "$M/v2_tabela_4.txt"; bash rs.sh p07_reimportar.cs 60 | res | tee -a "$M/v2_tabela_4.txt"; APLICOU=1
    compilar | tee "$M/v2_compilar_5.txt"
    play_cidade
    for N in Vitor Manu; do medir "CRU5_$N" 20 "$N" 0; medir "BASE5_$N" 15 "$N" 0; medir "PUX5_$N" 45 "$N" 1; done
    gancho 5; sair_play
    python "$P/v2_tabela.py" "$M" 5 | tee "$M/v2_tabela_5.txt"
    if ! grep -q "^PELE PASSOU" "$M/v2_tabela_5.txt"; then
      (cd "$P" && python aplicar8b.py --desfazer) | tee -a "$M/v2_tabela_5.txt"; bash rs.sh p07_reimportar.cs 60 | res | tee -a "$M/v2_tabela_5.txt"
      echo "pele não zerou com o aplicar8b: DESFEITO" | tee -a "$M/v2_tabela_5.txt"; APLICOU=0
    fi
  fi
fi
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/pipa_parado.anim PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/puxar_linha.anim "$P" tools/ue/rs/p07_medir.cs tools/ue/rs/p07_reimportar.cs production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): vaga P07_PELE_V2 — pele no clipe puro/empinando/puxando, aplicar8b só se acusar, regressão até 120 s

Task: P07 / BUG-ROUPA-NPC-AXILA

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_PELE_V2')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "tempo: $(( $(date +%s) - INICIO )) s; aplicar8b ficou: $APLICOU"; cat "$M"/v2_tabela_*.txt 2>/dev/null
