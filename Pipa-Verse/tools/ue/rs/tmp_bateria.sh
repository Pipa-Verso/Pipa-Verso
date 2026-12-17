O="$1"; mkdir -p "$O"
timeout 60 bash rs.sh tmp_biog.cs 40 >/dev/null 2>&1; sleep 17; timeout 60 bash rs.sh tmp_biol.cs 40 2>&1 | grep -ao '"result":"[^"]*' > "$O/bio.txt"
timeout 60 bash rs.sh tmp_rig.cs 40 >/dev/null 2>&1; sleep 14; timeout 60 bash rs.sh tmp_ril.cs 40 2>&1 | grep -ao '"result":"[^"]*' | sed 's/\n/\n/g' > "$O/ritmo.txt"
for k in $(seq 1 10); do timeout 60 bash rs.sh tmp_p3g.cs 40 >/dev/null 2>&1; sleep 5; timeout 60 bash rs.sh tmp_p3l.cs 40 > "$O/m_$k.txt" 2>&1; sleep 2; r=$(timeout 60 bash rs.sh tmp_p3c.cs 40 2>&1 | grep -ao '"result":"[^"]*'); if echo "$r" | grep -q gravando; then sleep 5; timeout 60 bash rs.sh tmp_p3l.cs 40 > "$O/c_$k.txt" 2>&1; fi; sleep 2; done
for t in m c; do for f in "$O"/${t}_*.txt; do [ -f "$f" ] && grep -ao '"result":"[^"]*' "$f" | sed 's/"result":"//; s/\n/\n/g'; done | grep Empinador > "$O/resumo_$t.txt"; done
cat "$O/bio.txt"; echo; echo "RITMO:"; cut -c1-110 "$O/ritmo.txt" | head -8
echo "PARADO/ANDANDO: $(wc -l < "$O/resumo_m.txt") medidas; com arrasto >2,2 cm: $(grep -c '(' "$O/resumo_m.txt")"; grep '(' "$O/resumo_m.txt" | cut -c1-300
echo "CORRENDO: $(wc -l < "$O/resumo_c.txt") medidas; com arrasto: $(grep -c '(' "$O/resumo_c.txt")"; grep '(' "$O/resumo_c.txt" | cut -c1-300
