import io
p = 'regressao.sh'
s = io.open(p, encoding='utf-8').read()
def tr(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)

tr('# Uso (com tools/.trava_unity do P06',
   '# Ajuste 25/11 (Premiere aberto, memória apertada): Play com ≥ 9 GB livres; se a guarda cortar, fecha o Unity, reabre e tenta UMA vez\n'
   '# de novo (retomando o que já mediu); se cortar outra vez, solta a trava, deixa a linha P06 na fila e para avisando. Medida em 2 tomadas:\n'
   '# arenaA (180 s, só o essencial: carros na vista e carro × carro, mais leve) e arenaB (120 s, tudo: rodas, malha, gente/poste, parado,\n'
   '# fotos de perto) — juntas são os 5 min de observação; cada tomada vai para o resumo assim que termina.\n'
   '# Uso (com tools/.trava_unity do P06')
tr('PTS="arena,430,-115,370,-130"; SEG=300;', 'TOMA_A="arenaA,430,-115,370,-130,180"; TOMA_B="arenaB,430,-115,370,-130,120"; SEG=300; CORTES="$D/.cortes_$ROT";')
# guarda corta: salva as tomadas prontas e tenta de novo uma vez
tr('fim(){ local cod=$1; shift; diga "PAROU ($cod): $*";',
   'guardar_tomadas(){ [ -f "$D/andamento_p06.txt" ] || return 0; for t in arenaA arenaB; do grep -q "^${ROT}_$t: " "$RES" 2>/dev/null || grep -a "^${ROT}_$t: " "$D/andamento_p06.txt" >> "$RES"; done; }\n'
   'fim(){ local cod=$1; shift; diga "PAROU ($cod): $*"; guardar_tomadas;')
tr('rs com_gravar.cs 30 >/dev/null; restaurar; kill "$VIGIA" 2>/dev/null; rm -f "$T/ue/rs/p06tmp_"*.cs; exit "$cod"; }',
   'rs com_gravar.cs 30 >/dev/null; restaurar; kill "$VIGIA" 2>/dev/null; rm -f "$T/ue/rs/p06tmp_"*.cs\n'
   '  if [ "$cod" = 5 ]; then local n; n=$(( $(cat "$CORTES" 2>/dev/null || echo 0) + 1 )); echo $n > "$CORTES"\n'
   '    if [ "$n" -lt 2 ]; then diga "guarda cortou (1ª vez): fecho o Unity, reabro e tento UMA vez de novo (retomando)"; unity_fechar; exec bash "$D/regressao.sh" "$ROT"; fi\n'
   '    rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity" 2>/dev/null\n'
   '    diga "guarda cortou de novo (2ª vez): SOLTEI a trava do Unity, a linha P06 continua na fila — AVISAR O COORDENADOR"; fi\n'
   '  exit "$cod"; }')
tr('criterios(){ grep -a "^${ROT}_arena: " "$RES" | head -1 | PYTHONIOENCODING=utf-8 python -c "\nimport sys,re; l=sys.stdin.read()\nif not l: print(\'SEM MEDIDA\'); sys.exit(2)\ng=lambda k,t=float: t(re.search(k+r\'=(-?[\\d.]+)\',l).group(1))\nn=g(\'amostras\',int); v=g(\'vista_max\',int); p=g(\'pen_max\');',
   'criterios(){ grep -a "^${ROT}_arena[AB]: " "$RES" | PYTHONIOENCODING=utf-8 python -c "\nimport sys,re; ls=sys.stdin.read().splitlines(); A=[x for x in ls if \'_arenaA: \' in x]; B=[x for x in ls if \'_arenaB: \' in x]\nif not A or not B: print(\'SEM MEDIDA (falta a tomada \'+(\'A\' if not A else \'B\')+\')\'); sys.exit(2)\na,l=A[0],B[0]\nga=lambda k,t=float: t(re.search(k+r\'=(-?[\\d.]+)\',a).group(1))\ng=lambda k,t=float: t(re.search(k+r\'=(-?[\\d.]+)\',l).group(1))\nn=ga(\'amostras\',int)+g(\'amostras\',int); v=max(ga(\'vista_max\',int),g(\'vista_max\',int)); p=max(ga(\'pen_max\'),g(\'pen_max\')); pa0=ga(\'parado_max_na_vista\');')
tr("pa=g('parado_max_na_vista');", "pa=max(pa0,g('parado_max_na_vista'));")
tr("seg=g('amostras',int)/10.0", "seg=n/10.0")
tr('if grep -q "^${ROT}_arena: " "$RES" 2>/dev/null; then',
   'if grep -q "^${ROT}_arenaA: " "$RES" 2>/dev/null && grep -q "^${ROT}_arenaB: " "$RES" 2>/dev/null; then')
tr('LV=$(livreGB); abaixo "$LV" 10 && fim 3 "livre ${LV} GB < 10 GB com o editor recém-aberto: Play não começa"',
   'LV=$(livreGB); abaixo "$LV" 9 && fim 3 "livre ${LV} GB < 9 GB com o editor recém-aberto: Play não começa"')
tr('rm -f "$D/andamento_p06.txt"; sed "s#@ARG@#$ROT;$SEG;$PTS#g"',
   'PTS="$TOMA_A|$TOMA_B"; grep -q "^${ROT}_arenaA: " "$RES" 2>/dev/null && { PTS="$TOMA_B"; diga "retomada: a tomada A já está medida, meço só a B"; }\n'
   'rm -f "$D/andamento_p06.txt"; sed "s#@ARG@#$ROT;$SEG;$PTS#g"')
tr('cat "$D/andamento_p06.txt" >> "$L"; grep -a "^${ROT}_arena: " "$D/andamento_p06.txt" > "$RES"\nN=$(( $(wc -l < "$D/medida_${ROT}_arena.csv") - 1 )); diga "MEDIU $N amostras (CSV) em $(( $(date +%s) - TPLAY )) s de Play"',
   'cat "$D/andamento_p06.txt" >> "$L"; guardar_tomadas; rm -f "$CORTES"\n'
   'N=0; for t in arenaA arenaB; do [ -f "$D/medida_${ROT}_$t.csv" ] && N=$(( N + $(wc -l < "$D/medida_${ROT}_$t.csv") - 1 )); done; diga "MEDIU $N amostras (CSV, tomadas A+B) em $(( $(date +%s) - TPLAY )) s de Play"')
tr('"tools/pedidos_2026-11-23/p06_transito/medida_${ROT}_arena.csv" )',
   '"tools/pedidos_2026-11-23/p06_transito/medida_${ROT}_arenaA.csv" "tools/pedidos_2026-11-23/p06_transito/medida_${ROT}_arenaB.csv" )')
tr('  git add -- "${CAM[@]}" 2>/dev/null', '  local C2=(); for f in "${CAM[@]}"; do [ -f "$f" ] && C2+=( "$f" ); done; CAM=( "${C2[@]}" )\n  git add -- "${CAM[@]}" 2>/dev/null')
io.open(p, 'w', encoding='utf-8').write(s)
print('ok')
