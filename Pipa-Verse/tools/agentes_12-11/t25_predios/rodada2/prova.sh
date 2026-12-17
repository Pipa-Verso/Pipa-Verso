#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
# 0) mundo livre + diálogo fechado (na Fase B o diálogo do Digo ficou aberto e prendeu a câmera em todas as fotos)
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
# t25 prova2 (ARG = antes | depois; padrão antes). Play já aberto com a cidade. ~2,5 min.
A="${1:-antes}"
sed "s#@ARG@#$A#" ue/rs/t25_prova2.cs > ue/rs/t25_prova2_r.cs
r=$(bash rs.sh t25_prova2_r.cs 60); res "$r"
[[ "$r" == *"ABORTADO"* ]] && exit 1
for i in $(seq 1 30); do sleep 10; grep -q "FIM\|ABORTADO" "agentes_12-11/t25_predios/fotos/prova2_$A.txt" 2>/dev/null && break; done
cat "agentes_12-11/t25_predios/fotos/prova2_$A.txt"
ls agentes_12-11/t25_predios/fotos/prova2_${A}_*.png | head -30
