#!/bin/bash
# T5: aplica as edições no Assets com a trava de código. Arquivo igual ao "antes" → cópia da versão nova; mudou → avisa (patch manual).
cd "D:/Pipa Verse/Pipa-Verse"
until mkdir tools/.trava_codigo 2>/dev/null; do sleep 15; done
echo "T5 categorias loja $(date +%H:%M)" > tools/.trava_codigo/dono.txt
S=PipaVerse-Unity63/Assets/PipaVerse/Scripts; T=tools/pedidos_2026-11-18/t5
for f in Demo/Inventario.cs Demo/InventarioRodas.cs Historia/Equipamento.cs JogoCenasLoja.cs CarretelNaMao.cs Demo/VitrinePrevia.cs JogoEquipamento.cs JogoDemo.cs; do
  b=$(basename $f); a=$(ls $T/antes/$b.* | head -1)
  if cmp -s "$S/$f" "$a"; then cp "$T/novo/$b" "$S/$f"; echo "aplicado $f"; else echo "MUDOU $f (patch manual)"; fi
done
cp $T/novo/CarreteisQuebrada.cs $S/Demo/CarreteisQuebrada.cs && echo "novo Demo/CarreteisQuebrada.cs"
rm tools/.trava_codigo/dono.txt; rmdir tools/.trava_codigo
