#!/bin/bash
# t35 — rodada 4 (13/11): COMPLETA A BASE sob a balaustrada da laje (base4.txt, calculada fora do Unity por gerar_base.py).
# Coordenador: com a trava, FORA do Play. Não muda .cs de Assets (nada compila). Grava a cena + Recortes/T35/T35_Base_Cerca.asset.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ABORTADO: editor em Play"; exit 1; }
cp -n "../PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" "agentes_12-11/t35_cerca/rodada4/ReeloCity_antes_r4.unity"
bash rs.sh t35_base4_sim.cs 300
cat agentes_12-11/t35_cerca/rodada4/base4_simular.txt
grep -q "CRITÉRIO OK" agentes_12-11/t35_cerca/rodada4/base4_simular.txt || { echo "PARE: a simulação no Unity não deu 0 vão / 0 interpenetração — chamar o avaliador do t35 com base4_simular.txt"; exit 1; }
bash rs.sh t35_base4_apl.cs 300
cat agentes_12-11/t35_cerca/rodada4/base4_aplicar.txt
grep -q "^APLICADO" agentes_12-11/t35_cerca/rodada4/base4_aplicar.txt || { echo "PARE: não aplicou"; exit 1; }
echo "OK (esperado: cena salva=True, blocos !u!115=0) — agora Play NOVO e rodada4/prova.sh"
