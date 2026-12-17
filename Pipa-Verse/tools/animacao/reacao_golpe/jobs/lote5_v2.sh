cd "/d/Pipa Verse/Pipa-Verse/tools/animacao"
J=reacao_golpe/jobs
salva() { sh $J/disco3.sh >/dev/null && sh bl_reacao.sh $J/salvar.py 600 | tail -1 && sh $J/endb.sh; }
passou() {   # $1 = arquivo com a saída do conferidor
  grep -q "^1) BIOMECÂNICA OK" "$1" && grep -q "^2) torção braço (≤36°): OK" "$1" && grep -q "^3) .*OK — nenhuma" "$1" && grep -qE "^4\) colisão \(mm\): *$" "$1" && grep -q "4b) .*-> OK" "$1" && ! grep -q "contato.*FORA" "$1" && grep -q "^6) TREMOR: 0" "$1"
}
for m in "$@"; do
  echo "##### $m"; sh bl_reacao.sh "$J/g5a_$m.py" 3600 | grep -E "tempo|Traceback|Error|vassoura|line [0-9]"
  [ -f "$J/suav5_$m.py" ] && sh bl_reacao.sh "$J/suav5_$m.py" 600 | tail -1
  if [ "$m" = "olhar_ferido" ]; then salva; continue; fi
  sh bl_reacao.sh "$J/r4_$m.py" 3600 > /tmp/conf_$$.txt; grep -E "^[1-6]\)|4b\)|contato|Traceback" /tmp/conf_$$.txt | cut -c1-420
  if passou /tmp/conf_$$.txt; then echo "PASSOU $m"; salva; else echo "NAO PASSOU $m"; fi
done
echo FIM
