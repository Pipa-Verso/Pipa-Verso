cd "/d/Pipa Verse/Pipa-Verse/tools/animacao"
for m in "$@"; do
  echo "##### $m"; sh bl_reacao.sh "reacao_golpe/jobs/g5a_$m.py" 1800 | grep -E "tempo|Traceback|Error|parede|perna esticada|line [0-9]"
  sh bl_reacao.sh "reacao_golpe/jobs/r4_$m.py" 1800 | grep -E "^[1-7]\)|4b\)|contato|Traceback" | cut -c1-420
done
echo FIM
