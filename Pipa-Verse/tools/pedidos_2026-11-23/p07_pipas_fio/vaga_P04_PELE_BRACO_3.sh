#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P04_PELE_BRACO_3 (teto 20 min de relógio do editor pronto). TRÊS itens separados, cada um fica ou desfaz sozinho:
#  (0) LAÇO do pedido 7: aplicar12 (Rival.PodeLancarAqui + Missao.LevarAoLugar) + aplicar10 (tempo-limite da volta; só junto com o
#      12, porque sem ele o 10 relançava fora do posto — foi o que abriu o laço do Arthur). Teste: o Arthur posto 6 m contra o vento do
#      gancho do laço (-9,9; 13; 5), pipa guardada, 300 s vigiado: ≤ 1 enrosco nesse gancho, nenhum NPC com > 2 no mesmo gancho, a
#      MESMA pipa de volta ao ar e ficando ≥ 60 s. Antes (sessão B9, sem a correção): 11 enroscos no mesmo gancho em ~99 s.
#  (1) BRAÇO: aplicar9 --x=14 --y=4 (cópias _npc dos clipes e da pose de empinar, só NPC) + aplicar10 (tempo-limite de 40 s na volta
#      ao posto). Fica se: pele 0 em TODOS os quadros, ≥ 100 quadros por criança em CRU/BASE/PUX, 2 corpos × 2 crianças (escolhidas
#      pelo p07_corpos: voando e a ≤ 35 m do jogador), 0 junta fora, regressão do pedido 7 (provocadas e naturais) e md5 do jogador
#      intacto. Senão desfaz 9 e 10. A pegada NÃO desfaz o braço.
#  (2) PEGADA: aplicar11 (AjustePegadaNpc). CRU9P: mede a folga com sinal e o AJUSTE (alvo 3 mm fora) → põe → CRU9P2 confere nos 2
#      corpos (folga mínima entre 1 e 8 mm). Fica só se passar; senão desfaz só o 11.
#  Fotos 3 m antes × depois (Vitor, ou a 1ª criança): BASE9A (cópias desligadas) × BASE9, de frente e de costas, pés e cabeça pelos ossos.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P04_PELE_BRACO_3" || { echo "P04_PELE_BRACO_3 não é o 1º da fila"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — PELE_BRACO_3 — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
mkdir -p "$M/b9_rodada2"; for p in CRU9 BASE9 PUX9 FOTO9 LACO9 FORA9; do mv "$M"/${p}_* "$M"/${p}A_* "$M"/${p}P_* "$M"/${p}P2_* "$M/b9_rodada2/" 2>/dev/null; done
U6="$T/../PipaVerse-Unity63/Assets/PipaVerse"
ORIG=("$U6/Resources/AnimacoesJogadorGenies/pipa_parado.anim" "$U6/Resources/AnimacoesJogadorGenies/puxar_linha.anim" "$U6/Resources/pose_empinar_lados.json" "$U6/Scripts/Jogador.cs" "$U6/Scripts/Avatar/DigoNovoVisual.cs")
{ echo "originais antes:"; md5sum "${ORIG[@]}"; } > "$M/b10_md5.txt"
trava_cod() { for i in $(seq 1 30); do mkdir .trava_codigo 2>/dev/null && break; sleep 4; done; echo "P07 $1 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt; }
solta_cod() { rm -f .trava_codigo/dono.txt; rmdir .trava_codigo 2>/dev/null; }
py() { (cd "$P" && PYTHONIOENCODING=utf-8 python "$@") | tee -a "$M/b10_md5.txt"; }
trava_cod aplicar; py aplicar9.py --x=14 --y=4; py aplicar10.py; py aplicar11.py; py aplicar12.py; solta_cod
{ echo "originais depois (têm de ser iguais):"; md5sum "${ORIG[@]}"; } >> "$M/b10_md5.txt"
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
compilar() { for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done; bash rs.sh p07_compilar.cs 30 | res; }
sleep 5; compilar | tee "$M/b10_compilar.txt"
INICIO=$(date +%s); TETO=$((INICIO + 1200)); resta() { echo $((TETO - $(date +%s))); }
medir() {   # $1 rótulo, $2 segundos, $3 nome, $4 provocar? (1/0), $5 vigiar (nome)
  [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo para $1" | tee -a "$M/b10_md5.txt"; return 2; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  sed "s#@ARG@#$1|$2|baixa|-56,-28|$3${5:+|$5}#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res | tee -a "$M/b10_provocar.txt"; }
  for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep 3; done
}
nq() { local c; c=$(grep -c "PELE voltas:" "$M/$1_resumo.txt" 2>/dev/null); echo "${c:-0}"; }
npc() { sed "s#@ARG@#$1#" "$R/p07_npc_clipes.cs" > "$R/p07_npc_clipes_r.cs"; bash rs.sh p07_npc_clipes_r.cs 30 | res | tee -a "$M/b10_md5.txt"; }
EL="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
OK=0; grep -q "falhou=False" "$M/b10_compilar.txt" && ! grep -q "erros_console=[1-9]" "$M/b10_compilar.txt" && OK=1
if grep -aq "ReeloCity inteira" "$EL"; then echo "Editor.log diz ReeloCity inteira: NÃO entro no Play" | tee -a "$M/b10_md5.txt"; OK=0; fi
AJ=""
if [ $OK = 1 ]; then
  (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
  # crianças: voando e a ≤ 35 m do jogador (no ponto da medida), 2 de cada corpo; nomes em UTF-8 e sem o \r do Windows
  sed "s#@ARG@##" "$R/p07_medir.cs" > /dev/null; bash rs.sh p07_corpos.cs 30 | res | tee "$M/b10_corpos.txt"
  mapfile -t KIDS < <(PYTHONIOENCODING=utf-8 python - "$M/corpos.txt" <<'PY' | tr -d '\r'
import sys, collections
L = [l.strip().split("|")[:4] for l in open(sys.argv[1], encoding="utf-8") if l.count("|") >= 3]
L = [x for x in L if x[2] == "Voando" and 0 <= float(x[3]) <= 35.0]
L.sort(key=lambda x: (x[0] != "Vitor", float(x[3])))
por = collections.OrderedDict()
for n, c, e, d in L: por.setdefault(c, []); len(por[c]) < 2 and por[c].append(n)
for c in por:
    for n in por[c]: print(n)
PY
)
  echo "crianças (2 por corpo, voando, ≤ 35 m): ${KIDS[*]}" | tee -a "$M/b10_corpos.txt"
  K1="${KIDS[0]}"; K3="${KIDS[2]:-${KIDS[1]}}"
  # (0) LAÇO: o Arthur no lugar do laço, 300 s vigiado (medida normal da praça: enroscos por NPC e por gancho, volta, tempo no ar)
  sed "s#@ARG@#Arthur|-9.9,13,5|6#" "$R/p07_laco.cs" > "$R/p07_laco_r.cs"; bash rs.sh p07_laco_r.cs 30 | res | tee -a "$M/b10_laco.txt"
  sed "s#@ARG@#LACO9_Arthur|300|baixa|-9.9,5|-|Arthur#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  for i in $(seq 1 115); do [ -e "$M/LACO9_Arthur_resumo.txt" ] && break; sleep 3; done
  # (0b) FORA DA MALHA: K1 posta num ponto sem malha a < 12 m de um cabo, com a pipa presa nele; 180 s vigiada
  sed "s#@ARG@#$K1#" "$R/p07_fora_malha.cs" > "$R/p07_fora_malha_r.cs"; bash rs.sh p07_fora_malha_r.cs 30 | res | tee -a "$M/b10_laco.txt"
  sed "s#@ARG@#FORA9_$K1|180|baixa|-56,-28|-|$K1#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  for i in $(seq 1 75); do [ -e "$M/FORA9_${K1}_resumo.txt" ] && break; sleep 3; done
  # fotos 3 m antes × depois (mesma criança)
  npc 0; medir "BASE9A_$K1" 26 "$K1" 0; npc 1
  # (1) braço: CRU 22 s + BASE 26 s nas 4 (≥ 100 quadros; se não, repete)
  for N in "${KIDS[@]}"; do
    medir "CRU9_$N" 22 "$N" 0; [ "$(nq CRU9_$N)" -lt 100 ] && medir "CRU9_${N}_b" 15 "$N" 0
    medir "BASE9_$N" 26 "$N" 0; [ "$(nq BASE9_$N)" -lt 100 ] && medir "BASE9_${N}_b" 15 "$N" 0
  done
  # puxada: janela de 120 s; < 100 quadros → 2º enrosco
  for N in "$K1" "$K3"; do medir "PUX9_$N" 125 "$N" 1; [ "$(nq PUX9_$N)" -lt 100 ] && [ "$(resta)" -gt 110 ] && medir "PUX9_${N}_b" 70 "$N" 1; done
  # (2) pegada: mede, põe o AJUSTE, confere nos 2 corpos
  medir "CRU9P_$K1" 15 "$K1" 0
  AJ=$(grep -o "AJUSTE=[-0-9.|]*" "$M/CRU9P_${K1}_resumo.txt" 2>/dev/null | head -1 | cut -d= -f2)
  echo "ajuste da pegada medido em $K1: ${AJ:-SEM MEDIDA}" | tee -a "$M/b10_md5.txt"
  if [ -n "$AJ" ]; then sed "s#@ARG@#$AJ#" "$R/p07_pegada.cs" > "$R/p07_pegada_r.cs"; bash rs.sh p07_pegada_r.cs 30 | res | tee -a "$M/b10_md5.txt"
    medir "CRU9P2_$K1" 15 "$K1" 0; medir "CRU9P2_$K3" 15 "$K3" 0; fi
  touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  (cd "$P" && bash save.sh devolver)
fi
{ PYTHONIOENCODING=utf-8 python "$P/braco_tabela3.py" "$M"; echo "-- corpos:"; cat "$M/corpos.txt" 2>/dev/null; } | tee "$M/b10_tabela.txt"
trava_cod desfaz
if [ $OK = 1 ] && grep -q "^LACO PASSOU" "$M/b10_tabela.txt"; then echo "laço: fica (aplicar12 + aplicar10)" | tee -a "$M/b10_tabela.txt"
else py aplicar12.py --desfazer; py aplicar10.py --desfazer; echo "laço NÃO passou: aplicar12 e aplicar10 desfeitos" | tee -a "$M/b10_tabela.txt"; fi
if [ $OK = 1 ] && grep -q "^BRACO PASSOU" "$M/b10_tabela.txt"; then echo "braço: fica (aplicar9)" | tee -a "$M/b10_tabela.txt"
else py aplicar9.py --desfazer; echo "braço NÃO passou: aplicar9 desfeito" | tee -a "$M/b10_tabela.txt"; fi
if [ $OK = 1 ] && grep -q "^PEGADA PASSOU" "$M/b10_tabela.txt" && [ -n "$AJ" ]; then V=$(echo "$AJ" | awk -F'|' '{printf "%sf, %sf, %sf", $1, $2, $3}'); py aplicar11.py --valor="$V"
else py aplicar11.py --desfazer; echo "pegada NÃO passou: aplicar11 desfeito" | tee -a "$M/b10_tabela.txt"; fi
solta_cod
compilar | tee -a "$M/b10_tabela.txt"
{ echo "originais no fim:"; md5sum "${ORIG[@]}"; } >> "$M/b10_md5.txt"
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
for f in PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/pipa_parado_npc.anim PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/puxar_linha_npc.anim PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_empinar_lados_npc.json PipaVerse-Unity63/Assets/PipaVerse/Scripts/ClipesPipaNpc.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Personagem.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/PoseCalculadaGenies.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/CarretelNaMao.cs; do
  git add -A -- "$f" "$f.meta" 2>/dev/null; done
git add -- "$M"/b10_* "$M"/corpos.txt "$M/b9_rodada2" "$P/antes" "$P/vaga_P04_PELE_BRACO_3.sh" tools/ue/rs/p07_*.cs 2>/dev/null
for p in CRU9 BASE9 PUX9 LACO9 FORA9; do git add -- "$M"/${p}* 2>/dev/null; done
git add -- production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/ 2>/dev/null
RL=$(grep -q "^LACO PASSOU" "$M/b10_tabela.txt" && echo "laço PASSOU e fica (12+10)" || echo "laço NÃO passou, desfeito")
RB=$(grep -q "^BRACO PASSOU" "$M/b10_tabela.txt" && echo "braço PASSOU e fica (9)" || echo "braço NÃO passou, desfeito")
RP=$(grep -q "^PEGADA PASSOU" "$M/b10_tabela.txt" && echo "pegada PASSOU e fica" || echo "pegada não passou, só ela desfeita")
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(npc): vaga P04_PELE_BRACO_3 — o que aconteceu: $RL; $RB; $RP (tabela em medidas/b10_tabela.txt)

Task: P04_PELE_BRACO / BUG-PELE-PUXADA

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" || echo "COMMIT FALHOU"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P04_PELE_BRACO_3')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "FIM_B10 tempo $(( $(date +%s) - INICIO )) s"
