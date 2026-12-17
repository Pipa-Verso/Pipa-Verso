#!/bin/bash
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
# 0) mundo livre + diálogo fechado (na Fase B o diálogo do Digo ficou aberto e prendeu a câmera em todas as fotos)
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
# t25 prova4 (Play já aberto com a cidade, CARREGAMENTO TERMINADO; a prova espera a câmera seguir o jogador, até 240 s). ~1–5 min.
sed "s#@ARG@#depois#" ue/rs/t25_prova4.cs > ue/rs/t25_prova4_r.cs
r=$(bash rs.sh t25_prova4_r.cs 60); res "$r"
for i in $(seq 1 36); do sleep 10; grep -q "FIM\|ABORTADO" agentes_12-11/t25_predios/fotos/prova4_depois.txt 2>/dev/null && break; done
cat agentes_12-11/t25_predios/fotos/prova4_depois.txt
