#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
# 0) mundo livre + diálogo fechado (na Fase B o diálogo do Digo ficou aberto e prendeu a câmera em todas as fotos)
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
# t06 prova3 (Play já aberto com a cidade; ~2 min): janelas acesas nas CASAS (o Centro já passou na prova2).
cp ue/rs/t06_prova3.cs ue/rs/t06_prova3_r.cs
r=$(bash rs.sh t06_prova3_r.cs 60); res "$r"
for i in $(seq 1 24); do sleep 10; grep -q "FIM\|ABORTADO" agentes_12-11/t06_janelas_noite/prova3.txt 2>/dev/null && break; done
cat agentes_12-11/t06_janelas_noite/prova3.txt
ls agentes_12-11/t06_janelas_noite/fotos/t06p3_*.png
