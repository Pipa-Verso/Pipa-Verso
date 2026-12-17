#!/bin/bash
# t24 rodada 2 — CORREÇÃO DE CENA (os 8 prédios pulados, inclusive o 203 da foto). Coordenador: com a trava, FORA do Play.
# Não mexe em .cs de Assets (não compila nada). Grava a cena ReeloCity (SaveScene) e cria malhas aparadas em PrediosCentro/SemChao.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ABORTADO: editor em Play"; exit 1; }
cp -n "../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" "agentes_12-11/t24_chao_predio/rodada2/ReeloCity_antes_r2.unity"
bash rs.sh t24_cena2_sim.cs 200
cat agentes_12-11/t24_chao_predio/rodada2/simular2_saida.txt
# CRITÉRIO: 203_genipabu_build SEM "PULADO" e com apagar=2 aparar=1; nenhum "dy grande demais"/"achei"; no máximo 1 PULADO no total.
P=$(grep -c "PULADO" agentes_12-11/t24_chao_predio/rodada2/simular2_saida.txt)
grep -A1 "^203_genipabu_build" agentes_12-11/t24_chao_predio/rodada2/simular2_saida.txt | grep -q PULADO && { echo "PARE: 203 ainda pulado"; exit 1; }
[ "$P" -le 1 ] || { echo "PARE: $P prédios pulados na simulação — chamar o avaliador t24"; exit 1; }
bash rs.sh t24_cena2_apl.cs 300
cat agentes_12-11/t24_chao_predio/rodada2/aplicar2_saida.txt
# esperado no retorno: "APLICADO salvo=True !u!115=0"
