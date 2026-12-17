#!/bin/bash
# item 11: aplica os 4 patches por cima do Assets ATUAL (só com play=False e sem compilar)
cd "/d/Pipa Verse/Pipa-Verse/tools" || exit 1
D=agentes_29-10/item11_escolha_dia_noite; S=../PipaVerse-Unity63/Assets/PipaVerse/Scripts
r=$(bash rs.sh so_play.cs 50); echo "$r"; [[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || exit 1
mkdir -p $D/aplicado_antes
for f in Mundo/CicloDiaNoite Demo/MenuInicial UI/HudUI JogoDemo; do cp "$S/$f.cs" $D/aplicado_antes/; done
for f in Mundo/CicloDiaNoite Demo/MenuInicial UI/HudUI JogoDemo; do b=$(basename $f); patch --binary --dry-run -s "$S/$f.cs" < $D/$b.patch || { echo "FALHOU dry-run $b"; exit 1; }; done
for f in Mundo/CicloDiaNoite Demo/MenuInicial UI/HudUI JogoDemo; do b=$(basename $f); patch --binary -s --no-backup-if-mismatch "$S/$f.cs" < $D/$b.patch; done
echo aplicado
