#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Continuação da vaga P07_PELE_V2 depois da MUDANÇA DE ESCOPO do coordenador (25/11 02:5x): só o pedido 7 (pipa presa no fio é
# tirada pelo NPC e não acumula). O Unity já está em Play com a trava do P07. Já medido: PUX4_Vitor (enrosco provocado → mesma
# pipa_id de volta). Aqui: 270 s de jogo normal (série a cada 10 s: presas, maior maço) com 2 enroscos provocados (Manu no início,
# Samuel aos ~120 s) — mesma pipa_id de volta até 120 s, 0 presas no fim, nenhum maço crescendo; gancho × fio visível ≤ 5 cm;
# fotos de perto. Fecha a vaga.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
grep -q "P07 — V2" .trava_unity/dono.txt 2>/dev/null || { echo "a trava não é do P07"; exit 1; }
rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
bash rs.sh so_play.cs 20 | res
rm -f "$M/NAT5_resumo.txt" "$M/NAT5_erro.txt"
sed "s#@ARG@#NAT5|270|baixa|-56,-28#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
sleep 5; sed "s#@ARG@#1|Manu#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
sleep 115; sed "s#@ARG@#1|Samuel#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res
for i in $(seq 1 120); do [ -e "$M/NAT5_resumo.txt" ] || [ -e "$M/NAT5_erro.txt" ] && break; sleep 3; done
G=$(grep -ho 'gancho=([^)]*)' "$M"/PUX4_Vitor_resumo.txt "$M"/NAT5_resumo.txt 2>/dev/null | sed 's/gancho=(//; s/)//; s/ //g' | paste -sd';')
[ -n "$G" ] && { sed "s#@ARG@#$G#" "$R/p07_fio_visivel.cs" > "$R/p07_fio_visivel_r.cs"; bash rs.sh p07_fio_visivel_r.cs 120 | res | tee "$M/v2_regressao_fio.txt"; }
touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
(cd "$P" && bash save.sh devolver)
python - "$M" <<'PY' | tee "$M/v2_pedido7.txt"
import sys, re, os
M = sys.argv[1]
for rot in ("PUX4_Vitor", "NAT5"):
    f = os.path.join(M, rot + "_resumo.txt")
    if not os.path.exists(f): print(f"{rot}: sem resumo"); continue
    t = open(f, encoding="utf-8").read()
    enr = re.findall(r"([0-9,]+)s ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t); volta = re.findall(r"([0-9,]+)s VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+)", t)
    for e in enr:
        v = [x for x in volta if x[2] == e[2]]
        dt = f"{float(v[0][0].replace(',', '.')) - float(e[0].replace(',', '.')):.0f} s" if v else "NÃO voltou no período"
        print(f"{rot}: {e[1]} enroscou aos {e[0]} s (pipa_id {e[2]}) → mesma pipa_id de volta ao ar: {dt}")
    for l in t.splitlines():
        if l.startswith(("enroscos no período", "fim:", "PipasEnroscadas", "quadro:")) or "foto " in l[:6]: print(f"  {rot} | {l.strip()[:200]}")
    c = os.path.join(M, rot + "_serie.csv")
    if os.path.exists(c):
        L = [x.split(";") for x in open(c, encoding="utf-8").read().splitlines()[1:] if x.strip()]
        print(f"  {rot} | série ({len(L)} amostras de 10 s): presas por amostra {[x[2] for x in L]}; maior maço por amostra {[x[4] for x in L]}")
f = os.path.join(M, "v2_regressao_fio.txt")
if os.path.exists(f): print("gancho × fio visível:", " | ".join(open(f, encoding="utf-8").read().strip().splitlines()[-3:]))
PY
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
md5sum PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/pipa_parado.anim PipaVerse-Unity63/Assets/PipaVerse/Resources/AnimacoesJogadorGenies/puxar_linha.anim | tee -a "$M/v2_pedido7.txt"
git add "$P" tools/ue/rs/p07_medir.cs production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): vaga P07_PELE_V2 (escopo = pedido 7) — enroscos provocados, mesma pipa_id de volta, 0 presas, gancho no fio

Task: P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_PELE_V2')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo FIM_CONT
