# 08/12: 10 rodadas (parado/andando = gravar; correndo = correr), com o tempo do quadro no pior arrasto. Uso: bash medir.sh <pasta>
cd "D:/Pipa Verse/Pipa-Verse/tools"; O="$1"; mkdir -p "$O"
for k in $(seq 1 10); do timeout 60 bash rs.sh tmp_p4g.cs 40 >/dev/null 2>&1; sleep 5; timeout 60 bash rs.sh tmp_p4l.cs 40 > "$O/m_$k.txt" 2>&1; sleep 2; r=$(timeout 60 bash rs.sh tmp_p4c.cs 40 2>&1 | grep -ao '"result":"[^"]*'); if echo "$r" | grep -q gravando; then sleep 5; timeout 60 bash rs.sh tmp_p4l.cs 40 > "$O/c_$k.txt" 2>&1; fi; sleep 2; done
for t in m c; do for f in "$O"/${t}_*.txt; do [ -f "$f" ] && grep -ao '"result":"[^"]*' "$f" | sed 's/"result":"//; s/\n/\n/g'; done | grep Empinador > "$O/resumo_$t.txt"; done
echo "PARADO/ANDANDO: $(wc -l < "$O/resumo_m.txt") medidas; >2,2 cm: $(grep -c '(' "$O/resumo_m.txt")"; grep '(' "$O/resumo_m.txt" | cut -c1-330
echo "CORRENDO: $(wc -l < "$O/resumo_c.txt") medidas; >2,2 cm: $(grep -c '(' "$O/resumo_c.txt")"; grep '(' "$O/resumo_c.txt" | cut -c1-330
