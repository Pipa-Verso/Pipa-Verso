#!/bin/bash
# 28/10/2026: grava a física das caudas (pipas-modelo) no Assets. Só com play=False; se alguém mexeu em Pipa.cs/JogoEquipamento.cs
# depois da minha 1ª gravação, aplica só as minhas mudanças (patch) por cima da versão nova.
T="D:/Pipa Verse/Pipa-Verse/tools"; D="$T/historia/cap2/pipa/modelos_ref/unity"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
cd "$T"; r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False compilando=False"* ]] || { echo "EM PLAY/COMPILANDO - abortei"; exit 1; }
for f in Pipa.cs JogoEquipamento.cs; do
  if cmp -s "$S/$f" "$D/implantado/$f"; then cp "$D/Scripts/$f" "$S/$f"; echo "$f: copiado"
  else cp "$S/$f" "$D/implantado/$f.deles"; patch --binary -o "$D/Scripts/$f.mescla" "$S/$f" "$D/${f%.cs}.patch" && cp "$D/Scripts/$f.mescla" "$S/$f" && echo "$f: MESCLADO (outra sessão tinha mudado)" || { echo "$f: patch falhou - abortei"; exit 1; }; fi
done
cmp -s "$S/PipasModelos.cs" "$D/implantado/PipasModelos.cs" || { echo "PipasModelos.cs mudou por outro - abortei"; exit 1; }
cp "$D/Scripts/PipasModelos.cs" "$S/PipasModelos.cs"; cp "$D/Scripts/CaudaFisica.cs" "$S/CaudaFisica.cs"; echo "PipasModelos.cs + CaudaFisica.cs copiados"
