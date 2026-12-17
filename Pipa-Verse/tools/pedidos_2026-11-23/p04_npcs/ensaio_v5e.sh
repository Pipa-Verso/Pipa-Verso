# P04 (25/11, ordem do coordenador): ENSAIO dos juízes da V5e com os despejos REAIS já gravados (V5c/V5d), caminho feliz e falhas, FORA do Unity.
# Cada caso diz o esperado e o obtido; termina com "ENSAIO: n/n ok". Nada aqui toca o Unity nem Assets.
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; B="$W/bancos"; M="$W/medidas"; T="$W/ensaio_v5e_tmp"; mkdir -p "$T"
ok=0; n=0
caso() { local nome="$1" espera="$2"; shift 2; n=$((n+1)); local out; out=$("$@" 2>&1); if echo "$out" | grep -q -- "$espera"; then ok=$((ok+1)); echo "ok   $nome  ->  $(echo "$out" | grep -m1 -- "$espera" | cut -c1-110)"; else echo "FALHA $nome (esperava '$espera')"; echo "$out" | tail -3 | cut -c1-160; fi; }
# --- cadeira
caso "cadeira V5c (feliz: mede, despejo antigo avisa)" "MEDIU 4 quadros" python -I "$B/julga_cadeira.py" antes_cadeiraR
caso "cadeira V5d antes (mede 10)" "MEDIU 10 quadros" python -I "$B/julga_cadeira.py" antes
python -I - "$M" "$T" <<'PY'
import sys, json, glob, os, shutil
M, T = sys.argv[1], sys.argv[2]
src = sorted(glob.glob(os.path.join(M, "sentado_antes_cadeira_vila_q1_*.json")))[0]; d = json.load(open(src, encoding="utf-8"))
d1 = dict(d); d1["clipe_real"] = "idle_peso|genies=True"; json.dump(d1, open(os.path.join(M, "sentado_ensE1_cadeira_x_q1_x.json"), "w", encoding="utf-8"))
d2 = dict(d); d2["clipe_real"] = "sentado|genies=True"; d2["A"] = []; d2["AT"] = []; json.dump(d2, open(os.path.join(M, "sentado_ensE2_cadeira_x_q1_x.json"), "w", encoding="utf-8"))
PY
caso "cadeira: clipe_real = idle_peso aborta" "ABORTA este quadro: clipe_real = idle_peso" python -I "$B/julga_cadeira.py" ensE1
caso "cadeira: despejo sem malha aborta" "ABORTA: 0 quadros" python -I "$B/julga_cadeira.py" ensE2
caso "cadeira: fase sem despejo aborta" "ABORTA: 0 quadros" python -I "$B/julga_cadeira.py" nao_existe
rm -f "$M"/sentado_ensE?_cadeira_x_q1_x.json
# --- deslize
caso "deslize antes (feliz: MEDIU)" "MEDIU 43 pisadas" python -I "$B/julga_deslizar.py" antes
head -1 "$M/pe_quadro_antes.csv" > "$M/pe_quadro_ensE3.csv"
caso "deslize: 0 pisadas aborta" "ABORTA: menos de 8" python -I "$B/julga_deslizar.py" ensE3
caso "patch 15: CSV sem humanScale aborta" "ABORTA: CSV sem humanScale" python -I "$W/patch15/ajusta15.py" antes
rm -f "$M/pe_quadro_ensE3.csv"
# --- banco
P27=$(ls "$M"/pele_antes_Banco_027_*.json | head -1); PPA=$(ls "$M"/pele_antes_Banco_passeio_012_*.json | head -1); PAL=$(ls "$M"/pele_antes_Banco_alameda_18_*.json | head -1)
caso "banco passeio com teto 0,40 (feliz)" "ESCOLHIDO: 0" env SUBIDA_MAX=0.40 python -I "$B/skin_coxa.py" 0.60 "$PPA"
caso "banco passeio com teto antigo 0,32 recusa" "SEM SOLUÇÃO" env SUBIDA_MAX=0.32 python -I "$B/skin_coxa.py" 0.60 "$PPA"
caso "banco alameda sem malha aborta" "ABORTA: despejo da pele SEM a malha" python -I "$B/skin_coxa.py" 0.49 "$PAL"
caso "banco 027: só a mão entra" "LeftHand" python -I "$B/mao_fora.py" 0.58 "$P27" 15 0.20 0.365
echo "ENSAIO: $ok/$n ok"
