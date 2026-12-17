#!/bin/bash
# 2B-reu (11/11/2026) — instala no Unity a animação APROVADA do réu ("Animação aprovada, pode levar ao unity").
# Rodar SÓ quando o coordenador mandar. Pega a trava tools/.trava_unity, confere play=False/compilando=False (so_play.cs),
# copia, reimporta, otimiza os .glb (otimiza_glb_resources, prefixo reu_) e solta a trava. Não mexe em .cs nem na cena.
#  - Resources/pose_reu_{pegar,girar,arremessar,puxar}.json  → PoseCalculadaGenies (mesmo caminho dos golpes/segurar_foto/gari)
#  - Resources/Reu/reu_pedra.glb, reu_meada.glb            → prefabs Resources/Reu/reu_pedra|reu_meada (o .glb vai para FonteGlb)
# O reu_config.json NÃO é copiado aqui (é do 2A).
set -u
T="/d/Pipa Verse/Pipa-Verse/tools"; S="$T/reu/unity/Resources"
A="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources"
TRAVA="$T/.trava_unity"
if ! mkdir "$TRAVA" 2>/dev/null; then echo "TRAVA OCUPADA ($(cat "$TRAVA/dono.txt" 2>/dev/null)) — nada feito"; exit 1; fi
echo "2B-reu: instalar animação do réu $(date +%H:%M)" > "$TRAVA/dono.txt"
soltar() { rm -f "$TRAVA/dono.txt"; rmdir "$TRAVA" 2>/dev/null; }
trap soltar EXIT
cd "$T"
E=$(bash rs.sh so_play.cs 50)
echo "$E"
echo "$E" | grep -q "play=False compilando=False" || { echo "Unity em Play/compilando — nada copiado"; exit 2; }
# backup do que existir com o mesmo nome
BK="$T/reu/unity/antes_$(date +%Y%m%d_%H%M)"; mkdir -p "$BK"
for f in pose_reu_pegar pose_reu_girar pose_reu_arremessar pose_reu_puxar; do
  [ -f "$A/$f.json" ] && cp "$A/$f.json" "$BK/"
  cp "$S/$f.json" "$A/$f.json"
done
mkdir -p "$A/Reu"
cp "$S/Reu/reu_pedra.glb" "$S/Reu/reu_meada.glb" "$A/Reu/"
echo "copiado: 4 poses + 2 glb"
bash rs.sh refresh.cs 300
# otimiza os .glb de Resources com prefixo reu_ (texturas → PNG comprimido ≤1024, malha simplificada se > 20 mil vértices, prefab)
sed 's#@ARG@#fazer:0.5:reu_#g' "$T/ue/rs/otimiza_glb_resources.cs" > "$T/ue/rs/otimiza_glb_reu.cs"
bash rs.sh otimiza_glb_reu.cs 300
bash rs.sh estado.cs 50 2>/dev/null || true
grep -c "error CS" "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null | sed 's/^/linhas "error CS" no Editor.log: /'
echo "pronto — trava solta"
