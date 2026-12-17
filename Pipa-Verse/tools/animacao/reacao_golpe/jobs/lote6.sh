cd "/d/Pipa Verse/Pipa-Verse/tools/animacao"
J=reacao_golpe/jobs
salva() { sh $J/disco3.sh >/dev/null && sh bl_reacao.sh $J/salvar.py 600 | tail -1 && sh $J/endb.sh; }
tocar() {
  L=$(tr -s ' 
' '
' < $J/lote6_passou.txt | grep -v '^$' | awk '!a[$0]++' | sed 's/.*/"&"/' | paste -sd, -)
  { echo "ACOES=[$L]"; tail -n +2 $J/tocar_lote5_base.py; } | sed 's/"LOTE 5 (/"LOTE 6 (/' > $J/tocar_lote6.py
  sh bl_reacao.sh $J/tocar_lote6.py 600 | grep tocando
}
passou() {
  grep -q "^1) BIOMECÂNICA OK" "$1" && grep -q "^2) torção braço (≤36°): OK" "$1" && grep -q "^3) .*OK — nenhuma" "$1" && grep -qE "^4\) colisão \(mm\): *$" "$1" && grep -q "4b) .*-> OK" "$1" && ! grep -q "contato.*FORA" "$1" && grep -q "^6) TREMOR: 0" "$1"
}
NP=0
for m in "$@"; do
  echo "##### $m $(date +%H:%M)"
  if [ "$m" = "SO_CONF_andar_jeito_4" ]; then m=andar_jeito_4; else sh bl_reacao.sh "$J/g6_$m.py" 3600 > /tmp/g6_$$.txt; fi grep -E "tempo|Traceback|Error|vassoura|parede|velocidade|perna esticada|line [0-9]" /tmp/g6_$$.txt
  if [ -f /tmp/g6_$$.txt ]; then CT=$(grep -o "contatos {.*}" /tmp/g6_$$.txt | sed 's/^contatos //; s/ //g; s/(\([0-9]*\),\([0-9]*\))/(\1,\2)/g')
  [ -z "$CT" ] && { echo "SEM CONTATOS (falhou a geração)"; continue; }
  sh $J/mk_r4.sh "$m" "()" "()" "$CT"; fi; rm -f /tmp/g6_$$.txt
  [ -f "$J/suav6_$m.py" ] && sh bl_reacao.sh "$J/suav6_$m.py" 600 | tail -1
  sh bl_reacao.sh "$J/r4_$m.py" 3600 > /tmp/c6_$$.txt; grep -E "^[1-6]\)|4b\)|contato|Traceback" /tmp/c6_$$.txt | cut -c1-380
  if passou /tmp/c6_$$.txt; then echo "PASSOU $m"; echo "$m" >> $J/lote6_passou.txt; NP=$((NP+1)); if [ $((NP % 2)) -eq 0 ]; then salva; tocar; fi; else echo "NAO PASSOU $m"; fi
done
[ $((NP % 2)) -eq 1 ] && { salva; tocar; }
echo FIM
