#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
# 0) mundo livre + diálogo fechado (na Fase B o diálogo do Digo ficou aberto e prendeu a câmera em todas as fotos)
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
# t12 prova2 — num Play iniciado DEPOIS do rodada2/aplicar.sh (o componente registra os prédios no carregamento). ~1,5 min.
cp ue/rs/t12_prova2.cs ue/rs/t12_prova2_r.cs
r=$(bash rs.sh t12_prova2_r.cs 60); res "$r"
for i in $(seq 1 24); do sleep 10; grep -q "FIM" agentes_12-11/t12_interior_predio/prova2.txt 2>/dev/null && break; done
cat agentes_12-11/t12_interior_predio/prova2.txt
