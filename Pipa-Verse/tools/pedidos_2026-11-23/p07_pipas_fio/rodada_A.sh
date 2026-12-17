#!/bin/bash
# P07 — rodada A, UM setor por vez (lei "carregar por partes", ordem pós-queda 24/11 15:50). NÃO RODAR sem o coordenador liberar.
# Pré: trava do Unity na mão (dono.txt "P07 ..."), editor aberto FORA do Play, compilado com 0 erros, sem tools/.PARAR_MEMORIA,
#      RAM livre ≥ 8 GB. Cada setor: entra no Play → streaming na Baixa (célula do jogador + vizinhas) → mede 150 s com 3 enroscos
#      provocados perto do jogador (fotos sem o cartão, pose em TODOS os quadros, mesma pipa, por NPC) → fio visível dos ganchos →
#      sai do Play → devolve o save (cmp) → reinicia o editor se passou de 7 GB. Resultado gravado em medidas/ a cada 10 s.
# Uso: bash rodada_A.sh S1   |   bash rodada_A.sh S2
set -e
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; cd "$T"
declare -A PONTO=( [S1]="775,36" [S2]="-56,-28" )   # S1 = Praça do Vento (turma 0; a Rua da Vila não tinha empinador perto com o streaming na Baixa); S2 = Pracinha da Vila (turma 1)
S="${1:?setor S1 ou S2}"; PT="${PONTO[$S]}"
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,1)" | tr "," "."; }
unity() { powershell -NoProfile -Command "[math]::Round(((Get-Process Unity | Sort WorkingSet64 -Desc | Select -First 1).WorkingSet64)/1GB,2)" | tr "," "."; }
parar() { [ -e "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA: parei"; exit 1; }; L=$(livre); awk "BEGIN{exit !($L < 8)}" && { echo "livre $L GB < 8: parei"; exit 1; }; true; }
parar; echo "antes: livre $(livre) GB, Unity $(unity) GB"
mkdir -p "$P/medidas/velhas"; for f in "$P/medidas/A_${S}_"*; do [ -e "$f" ] && mv "$f" "$P/medidas/velhas/$(basename "$f" .txt)_$(date +%H%M).txt"; done   # resultado velho não pode valer como novo
if [ "$2" != "ja_em_play" ]; then
(cd "$P" && bash save.sh guardar)
bash "$P/guarda_livre.sh" &
bash rs.sh play_on.cs 30 | res
until bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True'; do sleep 8; done
for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 10; done
until bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]'; do sleep 10; done
bash rs.sh db_modo_livre.cs 30 | res
bash rs.sh p07_play_leve.cs 30 | res   # nível 0 do streaming + sem multidão/trânsito (empinadores e fios ficam)
for i in $(seq 1 40); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 10; done
fi
parar
[ -n "$ANG" ] && { sed "s#@ARG@#$ANG#" "$R/p07_angulo.cs" > "$R/p07_angulo_r.cs"; bash rs.sh p07_angulo_r.cs 30 | res; }
sed "s#@ARG@#A_$S|150|baixa|$PT#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
for i in $(seq 1 30); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o"; echo "$o" | grep -q "rodando" && break; sleep 10; done   # céu ainda sendo planejado = tenta de novo
sleep 8
sed "s#@ARG@#3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
until [ -e "$P/medidas/A_${S}_resumo.txt" ] || [ -e "$P/medidas/A_${S}_erro.txt" ] || grep -qs GUARDA "$P/medidas/guarda_livre.log"; do sleep 10; [ -e "$T/.PARAR_MEMORIA" ] && echo "PARAR_MEMORIA no meio: o script grava e para sozinho"; done
G=$(grep -ho 'gancho=([^)]*)' "$P/medidas/A_${S}_resumo.txt" | sed 's/gancho=(//; s/)//; s/ //g' | paste -sd';')
[ -n "$G" ] && { sed "s#@ARG@#$G#" "$R/p07_fio_visivel.cs" > "$R/p07_fio_visivel_r.cs"; bash rs.sh p07_fio_visivel_r.cs 120 | res; }
bash rs.sh p07_npcs.cs 30 | res > "$P/medidas/A_${S}_por_npc.txt"
touch "$P/guarda_fim"
bash rs.sh parar_play.cs 30 | res
until bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False'; do sleep 5; done
(cd "$P" && bash save.sh devolver)
U=$(unity); echo "depois: livre $(livre) GB, Unity $U GB"
awk "BEGIN{exit !($U >= 7)}" && echo "Unity ≥ 7 GB: REINICIAR o editor antes do próximo setor"
grep -E "pico do editor|enroscos no período|PipasEnroscadas|pose de quem puxa|pior |braço dentro|quadro:" "$P/medidas/A_${S}_resumo.txt"
