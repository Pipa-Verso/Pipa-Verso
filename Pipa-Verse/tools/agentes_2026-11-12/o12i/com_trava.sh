#!/bin/bash
# com_trava.sh <script.cs> <timeout_s> <descricao> : espera a trava do Unity, roda, solta.
T="D:/Pipa Verse/Pipa-Verse/tools/.trava_unity"
for i in $(seq 1 360); do
  if mkdir "$T" 2>/dev/null; then
    echo "o12i $3 $(date)" > "$T/dono.txt"
    P=$(bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" so_play.cs 30 2>&1)
    if echo "$P" | grep -q "play=True\|compilando=True"; then rm -f "$T/dono.txt"; rmdir "$T"; sleep 30; continue; fi
    bash "D:/Pipa Verse/Pipa-Verse/tools/rs.sh" "$1" "$2"; R=$?
    rm -f "$T/dono.txt"; rmdir "$T"; exit $R
  fi
  sleep 20
done
echo "TIMEOUT esperando trava"; exit 9
