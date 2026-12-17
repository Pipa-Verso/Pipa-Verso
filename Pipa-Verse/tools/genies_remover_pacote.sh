#!/bin/bash
# 13/10/2026 — Fase 4 do SDK próprio: tira o pacote Genies do projeto SEM apagar (vai para Backups) e traz para Assets só o que o
# jogo usa: os 31 arquivos de shader (com o .meta = mesmo GUID, os materiais continuam apontando certo) e o UniTask (MIT).
# Rodar com o Unity FORA do Play. Desfazer: mover de volta as pastas de Backups/genies_pacote_<data>.
set -e
PROJ="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
BK="/d/Pipa Verse/Backups/genies_pacote_$(date +%Y%m%d_%H%M)"
PKG="$PROJ/Packages/com.genies.avatar-sdk.client"
SHR="$PKG/Internal/Shaders/Runtime"
DEST="$PROJ/Assets/PipaVerse/AvatarProprio/Shaders"
LISTA="/d/Pipa Verse/Pipa-Verse/tools/ue/genies_dependencias.txt"
[ -d "$PKG" ] || { echo "pacote já removido"; exit 0; }
mkdir -p "$BK" "$DEST"
# 1) shaders usados (mesma estrutura de pastas abaixo de Internal/Shaders/Runtime)
n=0
while IFS=$'\t' read -r caminho resto; do
  rel="${caminho#Packages/com.genies.avatar-sdk.client/Internal/Shaders/Runtime/}"
  [ "$rel" = "$caminho" ] && { echo "fora de Shaders/Runtime: $caminho"; exit 1; }
  mkdir -p "$DEST/$(dirname "$rel")"
  mv "$SHR/$rel" "$DEST/$rel"; mv "$SHR/$rel.meta" "$DEST/$rel.meta"; n=$((n+1))
done < "$LISTA"
echo "shaders movidos: $n"
# 2) UniTask (biblioteca aberta, MIT) para Assets/Plugins
mkdir -p "$PROJ/Assets/Plugins"
mv "$PKG/Internal/UniTask" "$PROJ/Assets/Plugins/UniTask"; mv "$PKG/Internal/UniTask.meta" "$PROJ/Assets/Plugins/UniTask.meta"
echo "UniTask movido"
# 3) pacotes Genies, exemplos do SDK e a pasta gerenciada pelo SDK -> Backups
mv "$PKG" "$BK/"
[ -d "$PROJ/Packages/com.genies.artforge-sdk.client" ] && mv "$PROJ/Packages/com.genies.artforge-sdk.client" "$BK/"
[ -d "$PROJ/Assets/Samples/Genies Avatar SDK" ] && { mkdir -p "$BK/Samples"; mv "$PROJ/Assets/Samples/Genies Avatar SDK" "$BK/Samples/"; mv "$PROJ/Assets/Samples/Genies Avatar SDK.meta" "$BK/Samples/" 2>/dev/null || true; }
[ -d "$PROJ/Assets/Genies" ] && { mv "$PROJ/Assets/Genies" "$BK/Assets_Genies"; mv "$PROJ/Assets/Genies.meta" "$BK/" 2>/dev/null || true; }
echo "backup em: $BK"
ls "$BK"
