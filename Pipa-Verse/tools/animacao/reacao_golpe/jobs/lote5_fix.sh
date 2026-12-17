cd "/d/Pipa Verse/Pipa-Verse/tools/animacao"
J=reacao_golpe/jobs
for m in idle_raro_coçar idle_raro_alongar fumar ajudar gari; do
  echo "##### $m"; sh bl_reacao.sh "$J/g5a_$m.py" 3600 | grep -E "tempo|Traceback|Error|vassoura|line [0-9]"
  sh bl_reacao.sh "$J/r4_$m.py" 3600 | grep -E "^[1-6]\)|4b\)|contato|Traceback" | cut -c1-420
done
echo "##### carteiro (suavizado)"; sh bl_reacao.sh $J/suav5_ca.py 3600 | tail -1; sh bl_reacao.sh $J/r4_carteiro.py 3600 | grep -E "^[1-6]\)|4b\)" | cut -c1-300
echo FIM
