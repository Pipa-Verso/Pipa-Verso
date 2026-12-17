#!/bin/bash
# t35_cerca — correção da rodada 3 (13/11). Coordenador: com a trava, FORA do Play. Não muda .cs de Assets (nada compila).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ABORTADO: editor em Play"; exit 1; }
bash rs.sh t35_frente3_sim.cs 300
cat "agentes_12-11/t35_cerca/rodada3/frente3_simular.txt"
grep -q "CRITÉRIO OK" "agentes_12-11/t35_cerca/rodada3/frente3_simular.txt" || { echo "PARE: a simulação não passou no critério (CRITÉRIO OK) — chamar o avaliador do t35_cerca"; exit 1; }
bash rs.sh t35_frente3_apl.cs 300
cat "agentes_12-11/t35_cerca/rodada3/frente3_aplicar.txt"
grep -q "^APLICADO" "agentes_12-11/t35_cerca/rodada3/frente3_aplicar.txt" || { echo "PARE: não aplicou"; exit 1; }
echo "OK — agora Play NOVO e rodada3/prova.sh"
