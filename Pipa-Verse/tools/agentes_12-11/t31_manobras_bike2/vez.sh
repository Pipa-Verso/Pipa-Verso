#!/bin/bash
# t31: espera a vez na fila justa, pega a trava, aplica o patch + compila (sem Play), desfaz se der error CS, solta a trava
cd "D:/Pipa Verse/Pipa-Verse/tools"; D=agentes_12-11/t31_manobras_bike2
for i in $(seq 1 6000); do
  if [ "$(head -1 agentes_12-11/fila_trava.txt | tr -d '\r ')" = "t31" ] && mkdir .trava_unity 2>/dev/null; then
    echo "t31 manobras_bike2 $(date +%T) (aplicar Pedalar.cs pontual + compilar, sem Play)" > .trava_unity/dono.txt; sed -i '1d' agentes_12-11/fila_trava.txt
    echo "PEGUEI $(date +%T)"
    out=$(bash $D/aplicar.sh 2>&1); echo "$out"
    if echo "$out" | grep -q "error CS"; then
      echo "ERRO -> desfazendo"; mkdir agentes_12-11/travas/Pedalar.cs; cp $D/antes_aplicar_Pedalar.cs "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs"; rmdir agentes_12-11/travas/Pedalar.cs
      bash rs.sh refresh_simples.cs 120 | grep -o '"result":"[^"]*"'
    fi
    rm -f .trava_unity/dono.txt; rmdir .trava_unity; echo "SOLTEI $(date +%T)"; exit 0
  fi; sleep 6
done; echo desisti
