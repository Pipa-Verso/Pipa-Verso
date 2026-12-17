#!/bin/bash
# 30/10/2026 — instala no Assets a pipa (F segurado, linhas, postes) e a bike (subir em 0,8 s). Só fora do Play, com a trava.
# Uso: bash instalar.sh [desfazer]
T="D:/Pipa Verse/Pipa-Verse/tools"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"; cd "$(dirname "$0")"
declare -A D=( [Pipa.cs]=. [CombateLinha.cs]=. [Jogo.cs]=. [Entrada.cs]=. [Pedalar.cs]=. [JogoCapitulo1.cs]=. [HudUI.cs]=UI [ColisaoLinhas.cs]=. [ColisaoLinhas.cs.meta]=. [RedePipas.cs]=. [RedePipas.cs.meta]=. )
peguei=0; for i in $(seq 1 100); do mkdir "$T/.trava_unity" 2>/dev/null && { peguei=1; break; }; sleep 6; done
[ $peguei = 1 ] || { echo "trava ocupada: $(cat $T/.trava_unity/* 2>/dev/null)"; exit 1; }
echo "pipa/bike 30/10 (roupas): instalando scripts" > "$T/.trava_unity/dono.txt"
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; }
st=$(cd "$T" && timeout 80 bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"'); echo "$st"
echo "$st" | grep -q "play=False" || { echo "Unity em Play ou sem resposta: nada feito"; soltar; exit 1; }
if [ "$1" != desfazer ]; then
  for f in backup/*.antes-3010; do n=$(basename $f .antes-3010); a="$S/${D[$n]}/$n"; cmp -s "$f" "$a" || { echo "MUDOU no Assets desde a cópia: $n — nada feito"; soltar; exit 1; }; done
  DE=unity/Scripts
else DE=backup; fi
antes=$(grep -c "error CS" "$LOG")
for n in "${!D[@]}"; do
  if [ "$DE" = backup ]; then src="backup/$n.antes-3010"; [ -f "$src" ] && cp "$src" "$S/${D[$n]}/$n" || rm -f "$S/${D[$n]}/$n"
  else cp "unity/Scripts/$n" "$S/${D[$n]}/$n"; fi
done
echo "copiados de $DE"
(cd "$T" && timeout 300 bash rs.sh estado.cs 280 | grep -o '"result":"[^"]*"')
for i in $(seq 1 60); do r=$(cd "$T" && timeout 80 bash rs.sh estado.cs 50 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "compilando=False" && break; sleep 5; done
echo "$r"; depois=$(grep -c "error CS" "$LOG"); echo "error CS: antes $antes, depois $depois"
if [ "$depois" -gt "$antes" ] && [ "$DE" != backup ]; then
  grep "error CS" "$LOG" | tail -10
  for n in "${!D[@]}"; do src="backup/$n.antes-3010"; [ -f "$src" ] && cp "$src" "$S/${D[$n]}/$n" || rm -f "$S/${D[$n]}/$n"; done
  echo "ERRO: originais devolvidos"; (cd "$T" && timeout 300 bash rs.sh estado.cs 280 >/dev/null); soltar; exit 2
fi
soltar; echo INSTALADO
