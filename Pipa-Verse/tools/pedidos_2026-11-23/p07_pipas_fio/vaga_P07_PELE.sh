#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P07_PELE (teto 12 min de relógio): 1) a PELE (pele_P07.sh: base × puxando, Vitor e Manu, + regressão pós-rabiola), sem
# fechar a vaga; 2) a ROUPA: aplica aplicar7 (AxilaRoupa: pesos da manga na axila, passo único ao montar a peça), compila 0 erros,
# Play de novo: roupa base × puxando nas duas crianças + varredura de todas as peças de tronco com manga em repouso + zoom da axila.
# Critério da roupa: 0 vértice dentro (máx. ≤ 1 mm) nas duas crianças, base e puxando. Não passou → aplicar7 --desfazer.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
COMECO=$(date +%s); res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
(cd "$P" && NAO_FECHAR=1 bash pele_P07.sh > "$M/vaga_pele.txt" 2>&1); tail -12 "$M/vaga_pele.txt"
[ -d .trava_unity ] || { echo "sem trava (a pele parou antes): fim"; exit 1; }
FIM_ROUPA=$((COMECO + 690))
resta() { echo $((FIM_ROUPA - $(date +%s))); }
mkdir .trava_codigo && echo "P07 aplicar7 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
(cd "$P" && python aplicar7.py); rm .trava_codigo/dono.txt; rmdir .trava_codigo
for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
bash rs.sh p07_compilar.cs 30 | res | tee "$M/roupa7_compilar.txt"
if ! grep -q "erros_console=0" "$M/roupa7_compilar.txt"; then echo "compilação com erro: desfaço"; (cd "$P" && python aplicar7.py --desfazer); OK=0; else OK=1; fi
PASSOU=0
if [ $OK = 1 ] && [ "$(resta)" -gt 200 ]; then
  (cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
  bash rs.sh p07_repouso_todas.cs 60 | res | tail -25
  medir() { [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo para $1"; return; }; rm -f "$M/$1_resumo.txt"
    sed "s#@ARG@#$1|$2|baixa|-56,-28|$3#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
    for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | grep -q rodando && break; sleep 5; done
    [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res; }
    for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] && break; sleep 3; done; }
  for N in Vitor Manu; do medir "BASE3_$N" 25 "$N" 0; medir "PUX3_$N" 45 "$N" 1; done
  touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
  for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  (cd "$P" && bash save.sh devolver)
  python - "$M" <<'PY' | tee "$M/roupa7_tabela.txt"
import sys, re, os, statistics
M = sys.argv[1]; ok = True; n_ok = 0
LIM_DESLOC = 10.0   # mm: o vértice corrigido que se VÊ (a > 2 cm do tronco) não pode andar mais que 1 cm
print("| Criança | Estado | Quadros | ROUPA: quadros com vértice dentro | ROUPA: máx. | PELE: máx. | DESLOC visível máx. |"); print("|---|---|---|---|---|---|---|")
for n in ("Vitor", "Manu"):
    for est, rot in (("só empinando", "BASE3_" + n), ("puxando", "PUX3_" + n)):
        f = os.path.join(M, rot + "_resumo.txt")
        L = re.findall(r"VOLTAS sem costura: (\d+)/\d+ vértices dentro, prof ([0-9,]+)mm \([^)]*\) \| PELE voltas: (\d+) dentro, prof ([0-9,]+)mm", open(f, encoding="utf-8").read()) if os.path.exists(f) else []
        if not L: print(f"| {n} | {est} | 0 | — | — | — | — |"); ok = False; continue
        roupa = [float(x[1].replace(",", ".")) for x in L]; pele = [float(x[3].replace(",", ".")) for x in L]; den = sum(1 for x in L if int(x[0]) > 0)
        D = [float(x.replace(",", ".")) for x in re.findall(r"DESLOC visível ([0-9,]+)mm", open(f, encoding="utf-8").read())] or [0.0]
        print(f"| {n} | {est} | {len(L)} | {den} | {max(roupa):.1f} mm | {max(pele):.1f} mm | {max(D):.1f} mm |"); n_ok += 1
        if max(roupa) > 1.0 or max(D) > LIM_DESLOC: ok = False
ev = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio"
fotos = sorted(f for f in os.listdir(ev) if re.match(r"(BASE2|PUX2|BASE3|PUX3)_.*zoom_axila", f)) if os.path.isdir(ev) else []
print("fotos de zoom da axila (antes = BASE2/PUX2, depois = BASE3/PUX3):"); [print("  " + f) for f in fotos]
falta = [f"{r}_{n}" for r in ("BASE2", "PUX2", "BASE3", "PUX3") for n in ("Vitor", "Manu") if not any(x.startswith(f"{r}_{n}") for x in fotos)]
print("FALTAM fotos de: " + ", ".join(falta) if falta else "fotos: todas as 8 combinações têm zoom")
if any(x.startswith(("BASE3", "PUX3")) for x in falta): ok = False   # sem o zoom DEPOIS da correção não aprova
print("PASSOU" if ok and n_ok == 4 else "NÃO PASSOU")
PY
  grep -q "^PASSOU" "$M/roupa7_tabela.txt" && PASSOU=1
fi
if [ $PASSOU = 0 ] && grep -q "AxilaRoupa.Corrigir" ../PipaVerse-Unity63/Assets/PipaVerse/Scripts/AvatarProprio/FormaCorpo.cs; then
  mkdir .trava_codigo && echo "P07 desfaz aplicar7 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt
  (cd "$P" && python aplicar7.py --desfazer); rm .trava_codigo/dono.txt; rmdir .trava_codigo
  for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
  echo "roupa NÃO zerou: AxilaRoupa desfeito" | tee -a "$M/roupa7_tabela.txt"
fi
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add PipaVerse-Unity63/Assets/PipaVerse/Scripts/AvatarProprio "$P" production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): vaga P07_PELE — pele base x puxando, regressão pós-rabiola, roupa com AxilaRoupa (pesos da axila)

Task: P07 / BUG-ROUPA-NPC-AXILA

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_PELE')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "tempo total: $(( $(date +%s) - COMECO )) s"; cat "$M/pele_tabela.txt" "$M/pele_regressao.txt" "$M/roupa7_tabela.txt" 2>/dev/null
