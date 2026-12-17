#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# P07_PELE (6 min de relógio, sem correção nenhuma). Vitor (camiseta 9e0747) e Manu (moletom rec7sgn6): 30 s só EMPINANDO (linha de
# base) e depois PUXANDO a pipa do fio (pose atual do jogo), mesma medida manga×tronco (voltas, sem a costura). Tabela com máximo,
# mediana e nº de amostras de cada medida (nunca vale medida com 0 amostras). Zoom da axila em 1ª pessoa a ~0,9 m nos dois estados.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
INICIO=$(date +%s); TETO=$((INICIO + 360)); res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }; resta() { echo $((TETO - $(date +%s))); }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P07_PELE" || { echo "P07_PELE não é o 1º da fila"; exit 1; }
mkdir .trava_unity || exit 1; echo "P07 — pele e roupa — $(date '+%d/%m %H:%M')" > .trava_unity/dono.txt
powershell -NoProfile -Command "if (-not (Get-Process Unity -ErrorAction SilentlyContinue)) { Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11' }"
sleep 5; for i in $(seq 1 40); do bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
bash rs.sh p07_compilar.cs 30 | res | tee "$M/pele_compilar.txt"
INICIO=$(date +%s); TETO=$((INICIO + 360))   # os 6 min contam do editor pronto
(cd "$P" && bash save.sh guardar); rm -f "$P/guarda_fim"; bash "$P/guarda_livre.sh" &
bash rs.sh play_on.cs 30 | res
for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
for i in $(seq 1 30); do bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
for i in $(seq 1 30); do bash rs.sh p07_estado.cs 30 2>&1 | grep -q 'total=1[0-9][0-9]' && break; sleep 6; done
bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
for i in $(seq 1 20); do n=$(bash rs.sh p07_estado.cs 30 2>&1 | grep -o 'voando=[0-9]*' | cut -d= -f2); [ "${n:-0}" -ge 15 ] && break; sleep 6; done
medir() {   # $1 rótulo, $2 segundos, $3 nome, $4 provocar? (1/0)
  [ "$(resta)" -lt 40 ] && { echo "teto: sem tempo para $1"; return 2; }
  rm -f "$M/$1_resumo.txt" "$M/$1_erro.txt"
  sed "s#@ARG@#$1|$2|baixa|-56,-28|$3#" "$R/p07_medir.cs" > "$R/p07_medir_r.cs"
  for i in $(seq 1 8); do o=$(bash rs.sh p07_medir_r.cs 60 | res); echo "$o" | head -3; echo "$o" | grep -q rodando && break; sleep 5; done
  [ "$4" = 1 ] && { sleep 5; sed "s#@ARG@#1|$3#" "$R/p07_provocar.cs" > "$R/p07_provocar_r.cs"; bash rs.sh p07_provocar_r.cs 60 | res; }
  for i in $(seq 1 $(( ($2 + 30) / 3 ))); do [ -e "$M/$1_resumo.txt" ] || [ -e "$M/$1_erro.txt" ] && break; sleep 3; done
}
for N in Vitor Manu; do medir "BASE2_$N" 30 "$N" 0; medir "PUX2_$N" 60 "$N" 1; done
# regressão depois da rabiola (31d0aac58) e dos MeshCollider das molduras da Vila: 2 enroscos provocados (1 por criança acima) →
# mesma pipa volta, 0 presas no fim, gancho × superfície do fio ≤ 5 cm (gancho longe de fio = prendeu em outra coisa, ex. janela)
G=$(grep -ho 'gancho=([^)]*)' "$M"/PUX2_*_resumo.txt 2>/dev/null | sed 's/gancho=(//; s/)//; s/ //g' | paste -sd';')
[ -n "$G" ] && { sed "s#@ARG@#$G#" "$R/p07_fio_visivel.cs" > "$R/p07_fio_visivel_r.cs"; bash rs.sh p07_fio_visivel_r.cs 120 | res | tee "$M/pele_regressao_fio.txt"; }
python - "$M" <<'PY2' | tee "$M/pele_regressao.txt"
import sys, re, os
M = sys.argv[1]
for n in ("Vitor", "Manu"):
    f = os.path.join(M, "PUX2_" + n + "_resumo.txt")
    if not os.path.exists(f): print(f"{n}: sem resumo"); continue
    t = open(f, encoding="utf-8").read()
    enr = re.findall(r"ENROSCOU (\S+(?: \d)?) .*?pipa_id=(-?\d+)", t); volta = re.findall(r"VOLTOU A EMPINAR (\S+(?: \d)?) pipa_id=(-?\d+)", t)
    fim = re.search(r"presas agora (\d+)", t)
    print(f"{n}: enroscos {len(enr)} {enr} | voltou {volta} | mesma pipa: {any(v[1] == e[1] for v in volta for e in enr)} | presas no fim: {fim.group(1) if fim else '?'}")
PY2
touch "$P/guarda_fim"; bash rs.sh parar_play.cs 30 | res
for i in $(seq 1 30); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
(cd "$P" && bash save.sh devolver)
python - "$M" <<'PY' | tee "$M/pele_tabela.txt"
import sys, re, os, statistics
M = sys.argv[1]
print("| Criança | Estado | Quadros medidos | PELE: quadros com vértice dentro | PELE: máx. | PELE: mediana | Roupa: máx. |")
print("|---|---|---|---|---|---|---|")
for n in ("Vitor", "Manu"):
    for est, rot in (("só empinando (base)", "BASE2_" + n), ("puxando do fio", "PUX2_" + n)):
        f = os.path.join(M, rot + "_resumo.txt")
        if not os.path.exists(f): print(f"| {n} | {est} | 0 (sem resumo) | — | — | — | — |"); continue
        txt = open(f, encoding="utf-8").read()
        L = re.findall(r"VOLTAS sem costura: (\d+)/\d+ vértices dentro, prof ([0-9,]+)mm \([^)]*\) \| PELE voltas: (\d+) dentro, prof ([0-9,]+)mm", txt)
        if not L: print(f"| {n} | {est} | 0 | — | — | — | — |"); continue
        pele = [float(x[3].replace(",", ".")) for x in L]; roupa = [float(x[1].replace(",", ".")) for x in L]; den = sum(1 for x in L if int(x[2]) > 0)
        print(f"| {n} | {est} | {len(L)} | {den} | {max(pele):.1f} mm | {statistics.median(pele):.1f} mm | {max(roupa):.1f} mm |")
PY
[ -n "$NAO_FECHAR" ] && { echo "pele medida; vaga continua com a roupa"; exit 0; }
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
git add "$P" production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio tools/ue/rs/p07_medir.cs 2>/dev/null
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(pipas): P07_PELE — linha de base (só empinando) x puxando do fio, Vitor e Manu

Task: P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P07_PELE')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "tempo de Play: $(( $(date +%s) - INICIO )) s"
