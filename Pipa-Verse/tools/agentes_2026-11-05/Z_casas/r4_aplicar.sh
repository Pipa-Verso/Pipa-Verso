#!/bin/bash
# 05/11 agente Z rodada 4 — aplicar DEPOIS das 16h45 (editor principal aberto, parado, com a trava):
# 1) rodapé na base recuada do canto curvo do Predio_137 (Cube_Mat.3.1_0), 2) normais separadas em todos os Z_Rodape (sem placa preta).
T="D:/Pipa Verse/Pipa-Verse/tools"; Z="$T/agentes_2026-11-05/Z_casas"
echo "Predio_137_pr_dio_para_sketchfab 443.4 500.5 40" > "$Z/rodape_pontos.txt"; rm -f "$Z/rodape_chanfro.txt"
echo Predio_137_pr_dio_para_sketchfab > "$Z/rodape_lista.txt"; printf Predio_137_pr_dio_para_sketchfab > "$Z/filtro.txt"
echo aplicar_pontos > "$Z/rodape_modo.txt"; bash "$T/rs.sh" z_rodape.cs 600 | grep -o '"result":"[^\]*'
echo aplicar > "$Z/normais_modo.txt"; bash "$T/rs.sh" z_normais_fix.cs 120 | grep -o '"result":"[^"]*'
bash "$T/rs.sh" z_normais.cs 60 | grep -o '"result":"[^\]*'
bash "$T/rs.sh" z_varrer.cs 600 > /dev/null 2>&1; cp "$Z/varredura.jsonl" "$Z/varredura_r4.jsonl"; cut -c1-400 "$Z/varredura.jsonl"
cat > "$Z/foto_arg.txt" <<'F'
464.8 0.18 512.5 90 1.6 0.0 r4_depois_Predio_137_rente.png
464.8 0.35 512.5 90 6 1.4 r4_depois_Predio_137_olho.png
-61.0 0.10 53.6 -90 6 1.4 r4_depois_bikes_vila_oeste_olho.png
72.4 0.10 50.6 180 6 1.4 r4_depois_skate_vila_sul_olho.png
F
bash "$T/rs.sh" z_foto.cs 300 | grep -o '"success":[a-z]*'
