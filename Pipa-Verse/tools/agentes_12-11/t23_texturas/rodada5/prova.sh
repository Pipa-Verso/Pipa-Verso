#!/bin/bash
# t23 rodada5 (avaliador Fase E) — prova do metal FOSCO da Oficina_Quintal_G125 (tesoura: metal_compr.mat). Play JÁ aberto com a cidade.
# Critério: prova5.txt com "renderers (slots) com o .mat do asset: N>0" e "valor gravado no disco metal_compr: metallicFactor=0,00 roughnessFactor=0,60";
# fotos prova5_antes_metal_G125_{1,3}m.png (lâmina espelhada) × prova5_depois_* (fosca), mesma vista.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
res() { echo "$1" | grep -o "\"result\":\"[^\"]*\"\|\"error\":\"[^\"]*\"\|\"message\":\"[^U][^\"]*\"" | head -3; }
r=$(bash rs.sh db_modo_livre.cs 50); res "$r"
r=$(bash rs.sh fechar_dialogo.cs 50); res "$r"
if [[ "$r" == *"aberto=True"* || "$r" != *"result"* ]]; then echo "ABORTADO: diálogo continua aberto (ou editor sem resposta)"; exit 1; fi
PYTHONIOENCODING=utf-8 python agentes_12-11/t23_texturas/rodada5/gerar_prova5.py || exit 1
r=$(bash rs.sh t23_prova5.cs 60); res "$r"
[[ "$r" == *"ABORTADO"* ]] && exit 1
for i in $(seq 1 18); do sleep 10; grep -q "FIM\|ABORTADO" agentes_12-11/t23_texturas/prova5.txt 2>/dev/null && break; done
cat agentes_12-11/t23_texturas/prova5.txt
