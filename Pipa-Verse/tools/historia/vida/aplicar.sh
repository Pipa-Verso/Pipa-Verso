#!/bin/bash
# 16/10/2026 — aplica vida do jogador + HUD novo (só com o Unity FORA do Play; confere antes que ninguém mexeu nos arquivos)
cd "$(dirname "$0")"
S=../../../PipaVerse-Unity63/Assets/PipaVerse/Scripts; R=../../../PipaVerse-Unity63/Assets/PipaVerse/Resources
declare -A DEST=( [Dialogo.cs]=Demo [EstadoCampanha.cs]=Historia [Golpes.cs]=. [VidaNpc.cs]=Mundo [JogoEquipamento.cs]=. [MotorHistoria.cs]=Historia
  [EscolhaUI.cs]=Historia [HudUI.cs]=UI [JogoPrologo.cs]=. [JogoDemo.cs]=. )
ok=1
for f in "${!DEST[@]}"; do cmp -s "$S/${DEST[$f]}/$f" "backup/$f" || { echo "MUDOU desde o backup: ${DEST[$f]}/$f"; ok=0; }; done
[ $ok = 1 ] || { echo "PARADO: alguém mexeu — refazer o patch em cima da versão nova"; exit 1; }
for f in "${!DEST[@]}"; do cp "novo/$f" "$S/${DEST[$f]}/$f"; done
cp novo/JogoVida.cs "$S/"
mkdir -p "$R/Hud" "$R/Fontes"; cp novo/Hud/*.png "$R/Hud/"; cp novo/Fontes/* "$R/Fontes/"
echo "aplicado"
