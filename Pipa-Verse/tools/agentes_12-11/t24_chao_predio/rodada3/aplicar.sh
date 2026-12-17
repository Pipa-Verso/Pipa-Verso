#!/bin/bash
# t24 — correção da rodada 3 (13/11): só o prédio 95 (pulado na rodada 2). Coordenador: com a trava, FORA do Play. Não muda .cs de Assets.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ABORTADO: editor em Play"; exit 1; }
cp -n "../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" "agentes_12-11/t24_chao_predio/rodada3/ReeloCity_antes_r3.unity"
bash rs.sh t24_cena3_sim.cs 200
cat agentes_12-11/t24_chao_predio/rodada3/simular3_saida.txt
# CRITÉRIO: o 95 sem "PULADO", aparar=1 [Object_34], dy perto de -0,618
grep -q "PULADO\|NÃO ESTÁ" agentes_12-11/t24_chao_predio/rodada3/simular3_saida.txt && { echo "PARE: 95 ainda pulado — chamar o avaliador t24"; exit 1; }
bash rs.sh t24_cena3_apl.cs 300
cat agentes_12-11/t24_chao_predio/rodada3/aplicar3_saida.txt
grep -q "aparado Object_34" agentes_12-11/t24_chao_predio/rodada3/aplicar3_saida.txt || { echo "PARE: não aparou"; exit 1; }
echo "esperado no retorno do rs.sh: APLICADO salvo=True !u!115=0 — agora Play NOVO e rodada3/prova.sh"
