#!/bin/bash
# o12c: volta os 3 arquivos para a cópia de 13/11 e apaga o VagasEstacionados.cs (com a trava, fora do Play)
R="D:/Pipa Verse/Pipa-Verse"; S="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; A="$R/tools/agentes_2026-11-12/o12c_antes_2026-11-13"
cp "$A/TrafegoCidade.cs" "$S/Trafego/"; cp "$A/EstacionadosPerto.cs" "$A/CarroEstacionado.cs" "$S/Mundo/"; rm -f "$S/Mundo/VagasEstacionados.cs" "$S/Mundo/VagasEstacionados.cs.meta"
bash "$R/tools/rs.sh" o12c_refresh.cs 120 | grep -o '"result":"[^"]*"'
