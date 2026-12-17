#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P04_PELE_BRACO_2 (teto 15 min de relógio do editor pronto). Antes de abrir o Unity, com as travas:
#   aplicar9 --x=14 --y=4 (cópias _npc dos clipes e da pose de empinar, só NPC; jogador intacto, md5 conferido),
#   aplicar10 (tempo-limite de 40 s na volta ao posto depois de pegar a pipa caída: sem isso, fora da malha de navegação a criança
#   nunca voltava e a pipa nunca subia), aplicar11 (CarretelNaMao.AjustePegadaNpc, padrão zero; o valor é MEDIDO nesta vaga).
# Play:
#   0) corpos: p07_corpos → 2 crianças de cada corpo base (só existem 2 corpos: recmdZ4 "menino" e recmDqo "menina").
#   1) FOTO do pedido 7: enrosco provocado num cabo BAIXO e perto (2,5–7 m acima da mão, ≤ 12 m da criança); ponto 6–30 m com
#      campo de visão próprio (20–60°); só salva com a criança ≥ 15% da altura do quadro e a pipa ≥ 3%, raio livre.
#   2) Antes × depois a 3 m (mesma câmera, 45°, criança certa ≥ 40% da altura, nada na frente): BASE8A (cópias desligadas) × BASE8.
#   3) CRU8 20 s + BASE8 24 s nas 4 crianças; depois da 1ª CRU8, o ajuste da pegada medido ("PEGADA") vai para o jogo e
#      CRU8P 15 s em 1 criança de cada corpo confere mão × carretel (0 mm dentro).
#   4) PUX8 125 s com enrosco provocado em 1 criança de cada corpo; < 60 quadros puxando → 2º enrosco (PUX8b, 70 s).
# Critério: pele 0 em TODOS os quadros (CRU/BASE/PUX/FOTO); 0 junta fora; a criança provocada pega a MESMA pipa de volta em
# ≤ 120 s; ≥ 60 quadros de puxada por criança; 0 presas. Passou → fica (9 e 10); pegada fica só se 0 mm dentro. Não passou → desfaz.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P04_PELE_BRACO_2" || { echo "P04_PELE_BRACO_2 não é o 1º da fila"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — PELE_BRACO_2 — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
U6="$T/../PipaVerse-Unity63/Assets/PipaVerse"
ORIG=("$U6/Resources/AnimacoesJogadorGenies/pipa_parado.anim" "$U6/Resources/AnimacoesJogadorGenies/puxar_linha.anim" "$U6/Resources/pose_empinar_lados.json" "$U6/Scripts/Jogador.cs" "$U6/Scripts/Avatar/DigoNovoVisual.cs")
{ echo "originais antes:"; md5sum "${ORIG[@]}"; } > "$M/b9_md5.txt"
trava_cod() { for i in $(seq 1 30); do mkdir .trava_codigo 2>/dev/null && break; sleep 4; done; echo "P07 $1 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt; }
solta_cod() { rm -f .trava_codigo/dono.txt; rmdir .trava_codigo 2>/dev/null; }
desfaz_tudo() { trava_cod desfaz; (cd "$P" && PYTHONIOENCODING=utf-8 python aplicar9.py --desfazer; PYTHONIOENCODING=utf-8 python aplicar10.py --desfazer; PYTHONIOENCODING=utf-8 python aplicar11.py --desfazer) | tee -a "$M/b9_tabela.txt"; solta_cod; }
trava_cod aplicar
(cd "$P" && PYTHONIOENCODING=utf-8 python aplicar9.py --x=14 --y=4 && PYTHONIOENCODING=utf-8 python aplicar10.py && PYTHONIOENCODING=utf-8 python aplicar11.py) | tee -a "$M/b9_md5.txt"; solta_cod
{ echo "originais depois (têm de ser iguais):"; md5sum "${ORIG[@]}"; } >> "$M/b9_md5.txt"
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
compilar() { for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done; bash rs.sh p07_compilar.cs 30 | res; }
sleep 5; compilar | tee "$M/b9_compilar.txt"
INICIO=$(date +%s); TETO=$((INICIO + 900)); resta() { echo $((TETO - $(date +%s))); }
medir() {   # $1 rótulo, $2 segundos, $3 nome, $4 provocar? (1/0), $5 extra do provocar ("baixo")
  [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo para $1"; return 2; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  sed "s#@ARG@#$1|$2|baixa|-56,-28|$3#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3${5:+|$5}#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res | tee -a "$M/b9_provocar.txt"; }
  for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep 3; done
}
nq() { local c; c=$(grep -c "PELE voltas:" "$M/$1_resumo.txt" 2>/dev/null); echo "${c:-0}"; }
npc() { sed "s#@ARG@#$1#" "$R/p07_npc_clipes.cs" > "$R/p07_npc_clipes_r.cs"; bash rs.sh p07_npc_clipes_r.cs 30 | res | tee -a "$M/b9_md5.txt"; }
OK=0; grep -q "falhou=False" "$M/b9_compilar.txt" && ! grep -q "erros_console=[1-9]" "$M/b9_compilar.txt" && OK=1
# 25/11 05:37 (coordenador): antes do Play o Editor.log tem de dizer "cidade em pedaços", nunca "ReeloCity inteira"
EL="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
grep -a "derivados em dia\|cidade em pedaços\|ReeloCity inteira" "$EL" | tail -3 | tee -a "$M/b9_md5.txt"
if grep -aq "ReeloCity inteira" "$EL"; then echo "Editor.log diz ReeloCity inteira: NÃO entro no Play" | tee -a "$M/b9_md5.txt"; OK=0; fi
if [ $OK = 1 ]; then
  (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
  bash rs.sh p07_corpos.cs 30 | res | tee "$M/b9_corpos.txt"
  # 2 crianças de cada corpo (as que estão voando primeiro); sem dados, os nomes já medidos
  # 25/11: PYTHONIOENCODING (nome com acento) e tr -d '\r' (o Python no Windows termina a linha com CR: o nome ia com CR e nenhuma medida achava a criança)
  mapfile -t KIDS < <(PYTHONIOENCODING=utf-8 python - "$M/corpos.txt" <<'PY' | tr -d '\r'
import sys, collections
L = [l.strip().split("|") for l in open(sys.argv[1], encoding="utf-8") if l.count("|") >= 2]
por = collections.OrderedDict()
for n, c, e in sorted(L, key=lambda x: x[2] != "Voando"): por.setdefault(c, []); len(por[c]) < 2 and por[c].append(n)
out = [n for c in por for n in por[c]] or ["Vitor", "Manu", "Samuel", "Mel 2"]
for n in (out + ["Vitor", "Manu", "Samuel", "Mel 2"])[:4]: print(n)
PY
)
  echo "crianças: ${KIDS[*]}" | tee -a "$M/b9_corpos.txt"
  K1="${KIDS[0]}"; K3="${KIDS[2]:-Samuel}"
  # 1) foto do pedido 7 num cabo baixo (tenta as 4 até achar cabo baixo)
  for N in "${KIDS[@]}"; do medir "FOTO8_$N" 100 "$N" 1 baixo; grep -q "^${N}: sem cabo" "$M/b9_provocar.txt" 2>/dev/null && continue; break; done
  # 2) antes × depois a 3 m
  npc 0; medir "BASE8A_$K1" 24 "$K1" 0; npc 1
  # 3) CRU + BASE nas 4; ajuste da pegada medido na 1ª
  for N in "${KIDS[@]}"; do medir "CRU8_$N" 20 "$N" 0; medir "BASE8_$N" 24 "$N" 0; done
  AJ=$(grep -o "AJUSTE=[-0-9.|]*" "$M/CRU8_${K1}_resumo.txt" | head -1 | cut -d= -f2)
  echo "ajuste da pegada medido em $K1: $AJ" | tee -a "$M/b9_md5.txt"
  if [ -n "$AJ" ]; then sed "s#@ARG@#$AJ#" "$R/p07_pegada.cs" > "$R/p07_pegada_r.cs"; bash rs.sh p07_pegada_r.cs 30 | res | tee -a "$M/b9_md5.txt"
    medir "CRU8P_$K1" 15 "$K1" 0; medir "CRU8P_$K3" 15 "$K3" 0; fi
  # 4) puxada com janela de 120 s; < 60 quadros → 2º enrosco
  for N in "$K1" "$K3"; do medir "PUX8_$N" 125 "$N" 1
    if [ "$(nq PUX8_$N)" -lt 60 ] && [ "$(resta)" -gt 110 ]; then medir "PUX8b_$N" 70 "$N" 1; fi; done
  touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  (cd "$P" && bash save.sh devolver)
fi
{ PYTHONIOENCODING=utf-8 python "$P/braco_tabela.py" "$M"; echo "-- corpos:"; cat "$M/corpos.txt" 2>/dev/null; } | tee "$M/b9_tabela.txt"
if [ $OK = 1 ] && grep -q "^BRACO PASSOU" "$M/b9_tabela.txt"; then
  if grep -q "^PEGADA PASSOU" "$M/b9_tabela.txt" && [ -n "$AJ" ]; then V=$(echo "$AJ" | awk -F'|' '{printf "%sf, %sf, %sf", $1, $2, $3}'); trava_cod pegada; (cd "$P" && PYTHONIOENCODING=utf-8 python aplicar11.py --valor="$V") | tee -a "$M/b9_tabela.txt"; solta_cod
  else trava_cod pegada; (cd "$P" && PYTHONIOENCODING=utf-8 python aplicar11.py --desfazer) | tee -a "$M/b9_tabela.txt"; solta_cod; fi
  compilar | tee -a "$M/b9_tabela.txt"
else desfaz_tudo; compilar | tee -a "$M/b9_tabela.txt"; echo "NÃO PASSOU: aplicar9/10/11 DESFEITOS" | tee -a "$M/b9_tabela.txt"; fi
{ echo "originais no fim:"; md5sum "${ORIG[@]}"; } >> "$M/b9_md5.txt"
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
for f in PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/pipa_parado_npc.anim PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/puxar_linha_npc.anim PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_empinar_lados_npc.json PipaVerse-Unity63/Assets/PipaVerse/Scripts/ClipesPipaNpc.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Personagem.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/PoseCalculadaGenies.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs PipaVerse-Unity63/Assets/PipaVerse/Scripts/CarretelNaMao.cs; do
  [ -e "$f" ] && git add -- "$f" "$f.meta" 2>/dev/null; [ -e "$f" ] || git add -A -- "$f" "$f.meta" 2>/dev/null; done
git add -- "$M"/b9_* "$M"/corpos.txt "$P/antes" tools/ue/rs/p07_*.cs 2>/dev/null
for p in CRU8 BASE8 PUX8 FOTO8; do git add -- "$M"/${p}* 2>/dev/null; done
git add -- production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/ 2>/dev/null
RB=$(grep -q "^BRACO PASSOU" "$M/b9_tabela.txt" && echo "PASSOU, fica" || echo "NÃO passou, desfeito"); RP=$(grep -q "^PEGADA PASSOU" "$M/b9_tabela.txt" && echo "pegada 0 mm, fica" || echo "pegada não fechou")
FT=$(ls production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/FOTO8_*puxando_perto* 2>/dev/null | wc -l)
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(npc): vaga P04_PELE_BRACO_2 — resultado medido: braço $RB; $RP; fotos criança+pipa presa salvas pelo critério de tamanho: $FT

Task: P04_PELE_BRACO / BUG-PELE-PUXADA

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" || echo "COMMIT FALHOU"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P04_PELE_BRACO_2')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "FIM_B9 tempo $(( $(date +%s) - INICIO )) s"
