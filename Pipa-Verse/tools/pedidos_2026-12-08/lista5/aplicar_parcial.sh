#!/bin/bash
# 08/12/2026 23h: aplica SÓ Pipa.cs, AjustesCorteLinha.cs e CameraRig.cs (itens 3 e 4). Inventario/MenuInicial ficam como estão no
# Assets (o pente fino de design mexeu neles depois). Requer a trava nossa e copia/ recém-gerada por preparar.sh.
R="D:/Pipa Verse/Pipa-Verse"; L="$R/tools/pedidos_2026-12-08/lista5"; A="$R/PipaVerse-Unity63/Assets/PipaVerse"
grep -q "DESKTOP-NSEI3JI" "$R/tools/.trava_unity/dono.txt" 2>/dev/null || { echo "SEM A TRAVA"; exit 1; }
(cd "$A" && md5sum -c --quiet "$L/base_parcial.md5") || { echo "ASSETS MUDOU desde 08/12 22:35 — regerar a copia"; exit 1; }
mkdir -p "$L/antes_parcial/Scripts"
for f in Scripts/Pipa.cs Scripts/AjustesCorteLinha.cs Scripts/CameraRig.cs; do cp "$A/$f" "$L/antes_parcial/$f"; cp "$L/copia/$f" "$A/$f"; echo "aplicado $f"; done
