#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
# 0) mundo livre + diálogo fechado (na Fase B o diálogo do Digo ficou aberto e prendeu a câmera em todas as fotos)
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
# t06 prova2 (Play já aberto com a cidade; ~2,5 min): Vila e Centro às 21h com/sem janelas, 23h, 0h30, 3h, 12h.
cp ue/rs/t06_prova2.cs ue/rs/t06_prova2_r.cs
r=$(bash rs.sh t06_prova2_r.cs 60); res "$r"
for i in $(seq 1 30); do sleep 10; grep -q "FIM\|ABORTADO\|ERRO" agentes_12-11/t06_janelas_noite/prova2.txt 2>/dev/null && break; done
cat agentes_12-11/t06_janelas_noite/prova2.txt
ls agentes_12-11/t06_janelas_noite/fotos/t06p2_*.png
