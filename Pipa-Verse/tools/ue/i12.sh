#!/bin/bash
# uso: i12.sh "comando" ...  (roda i12_t.cs com cada comando em sequência)
cd "D:/Pipa Verse/Pipa-Verse"
for c in "$@"; do
  if [[ "$c" == sleep* ]]; then sleep ${c#sleep }; continue; fi
  echo "$c" > tools/ue/i12_cmd.txt
  bash tools/rs.sh i12_t.cs 60 2>&1 | grep -o '"result":"[^"]*"' | sed 's/^"result":/  /'
done
