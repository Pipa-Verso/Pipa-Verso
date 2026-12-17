#!/bin/bash
# 30/10/2026 — instala no Assets os scripts da Reelo Wear (peças do catálogo do avatar à venda) editados em tools/roupas/unity/cs/novo.
# Só com o Unity FORA do Play. Se a compilação der "error CS", devolve os originais (cs/antes) na hora.
# Uso: bash instalar.sh [desfazer]
cd "$(dirname "$0")"
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
# 31/10/2026: + abas Masculino/Feminino (PecaAvatar.publico, InventarioRodas, CriacaoGenies) e vagas Luvas/Meias/Cinto (AvatarMontado)
declare -A DEST=( [CatalogoAvatar.cs]=AvatarProprio [PecaAvatar.cs]=AvatarProprio [AvatarMontado.cs]=AvatarProprio [EstadoDemo.cs]=Demo [Inventario.cs]=Demo [InventarioRodas.cs]=Demo [CriacaoGenies.cs]=Demo [VitrinePrevia.cs]=Demo [JogoDemo.cs]=. [JogoCenasLoja.cs]=. )
TOOLS="D:/Pipa Verse/Pipa-Verse/tools"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
st=$(cd "$TOOLS" && timeout 80 bash rs.sh so_play.cs 50 | grep -o '"result":"[^"]*"')
echo "$st"; echo "$st" | grep -q "play=False" || { echo "Unity em Play: nada feito"; exit 1; }
DE=novo; [ "$1" = desfazer ] && DE=antes
if [ "$1" != desfazer ]; then
  for f in "${!DEST[@]}"; do cmp -s "cs/antes/$f" "$S/${DEST[$f]}/$f" || { echo "ATENÇÃO: $f no Assets mudou desde cs/antes — nada feito"; exit 3; }; done
fi
antes=$(grep -c "error CS" "$LOG")
for f in "${!DEST[@]}"; do cp "cs/$DE/$f" "$S/${DEST[$f]}/$f"; done
echo "copiados de cs/$DE"
(cd "$TOOLS" && timeout 600 bash rs.sh estado.cs 580 | grep -o '"result":"[^"]*"')
for i in $(seq 1 60); do
  r=$(cd "$TOOLS" && timeout 80 bash rs.sh estado.cs 50 | grep -o '"result":"[^"]*"'); echo "$r" | grep -q "compilando=False" && break; sleep 5
done
depois=$(grep -c "error CS" "$LOG")
echo "error CS no log: antes $antes, depois $depois"
if [ "$depois" -gt "$antes" ] && [ "$DE" = novo ]; then
  grep "error CS" "$LOG" | tail -10
  for f in "${!DEST[@]}"; do cp "cs/antes/$f" "$S/${DEST[$f]}/$f"; done
  echo "ERRO: originais devolvidos"; exit 2
fi
echo INSTALADO
