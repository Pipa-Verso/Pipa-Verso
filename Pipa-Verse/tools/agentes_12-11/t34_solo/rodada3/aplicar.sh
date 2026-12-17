#!/bin/bash
# t34_solo — correção da rodada 3 (13/11). Coordenador: com a trava, FORA do Play. Não muda .cs de Assets (nada compila).
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "ABORTADO: editor em Play"; exit 1; }
bash rs.sh t34_cena3_sim.cs 300
cat "agentes_12-11/t34_solo/rodada3/cena3_simular.txt"
grep -q "simular: tufos" "agentes_12-11/t34_solo/rodada3/cena3_simular.txt" || { echo "PARE: a simulação não passou no critério (simular: tufos) — chamar o avaliador do t34_solo"; exit 1; }
bash rs.sh t34_cena3_apl.cs 300
cat "agentes_12-11/t34_solo/rodada3/cena3_aplicar.txt"
grep -q "^APLICADO" "agentes_12-11/t34_solo/rodada3/cena3_aplicar.txt" || { echo "PARE: não aplicou"; exit 1; }
echo "OK — agora Play NOVO e rodada3/prova.sh"
