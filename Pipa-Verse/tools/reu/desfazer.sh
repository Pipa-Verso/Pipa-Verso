#!/bin/bash
# 11/11/2026 (agente 2A-reu-codigo): desfaz o réu (volta os 3 originais de tools/reu/antes e apaga os arquivos novos). Rodar de tools/ COM A TRAVA.
cd "D:/Pipa Verse/Pipa-Verse/tools" || exit 1
S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
RS="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources"
R="D:/Pipa Verse/Pipa-Verse/tools/reu"
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "em Play ou sem resposta: $r"; exit 1; }
cp "$R/antes/Pipa.cs" "$R/antes/PipasEnroscadas.cs" "$R/antes/JogoDemo.cs" "$S/" &&
rm -f "$S/ReuFisica.cs" "$S/ReuFisica.cs.meta" "$S/PedraReu.cs" "$S/PedraReu.cs.meta" "$S/ReuPipa.cs" "$S/ReuPipa.cs.meta" "$S/JogoReu.cs" "$S/JogoReu.cs.meta" "$RS/reu_config.json" "$RS/reu_config.json.meta" && echo "desfeito"
