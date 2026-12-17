#!/bin/sh
# Lote 6 rápido: gera -> confere (sem fotos) -> próxima; salva (disco ≥3 GB + ENDB) a cada 2 que passam e atualiza o tocador.
# Item "conf:<acao>" só confere (a ação já foi gerada).
cd "/d/Pipa Verse/Pipa-Verse/tools/animacao"
J=reacao_golpe/jobs
T=/tmp/l6b_$$
salva() { sh $J/disco3.sh >/dev/null && sh bl_reacao.sh $J/salvar.py 600 | tail -1 && sh $J/endb.sh; }
tocar() {
  L=$(grep -v '^$' $J/gc_passou.txt | awk '!a[$0]++' | sed 's/.*/"&"/' | paste -sd, -)
  { echo "ACOES=[$L]"; tail -n +2 $J/tocar_gc_base.py; } | sed 's/"LOTE 5 (/"GUARDA-CHUVA (/' > $J/tocar_gc.py
  sh bl_reacao.sh $J/tocar_gc.py 600 | grep tocando
}
passou() {
  grep -q "^1) BIOMECÂNICA OK" "$1" && grep -q "^2) torção braço (≤36°): OK" "$1" && grep -q "^3) .*OK — nenhuma" "$1" && grep -qE "^4\) colisão \(mm\): *$" "$1" && grep -q "4b) .*-> OK" "$1" && ! grep -q "contato.*FORA" "$1" && grep -q "^6) TREMOR: 0" "$1"
}
NP=0
for item in "$@"; do
  m=${item#conf:}
  echo "##### $m $(date +%H:%M)"
  if [ "$item" = "$m" ]; then
    sh bl_reacao.sh "$J/g6_$m.py" 3600 > $T.g; grep -E "tempo|Traceback|Error|vassoura|parede|line [0-9]" $T.g
    CT=$(grep -o "contatos {.*}" $T.g | sed 's/^contatos //; s/ //g')
    if [ -z "$CT" ]; then echo "SEM CONTATOS (falhou a geração)"; continue; fi
    sh $J/mk_r4.sh "$m" "()" "()" "$CT"
  fi
  [ -f "$J/suav6_$m.py" ] && sh bl_reacao.sh "$J/suav6_$m.py" 600 | tail -1
  sh bl_reacao.sh "$J/r4_$m.py" 3600 > $T.c; grep -E "^[1-6]\)|4b\)|contato|Traceback" $T.c | cut -c1-300
  GCL=$(grep "guarda-chuva:" $T.g 2>/dev/null); echo "$GCL"
  GOK=$(echo "$GCL" | python -I -c "import sys,re; t=sys.stdin.read(); n=[float(x) for x in re.findall(r'\(mm\) (-?[0-9.]+)', t)]; print('ok' if len(n)==3 and n[0]<=0.0 and n[1]<=8.0 and n[2]>=30.0 else 'nao')")
  if passou $T.c && [ "$GOK" = "ok" ]; then
    echo "PASSOU $m"; echo "$m" >> $J/gc_passou.txt; NP=$((NP + 1))
    salva; tocar
  else echo "NAO PASSOU $m"; fi
done

echo FIM
