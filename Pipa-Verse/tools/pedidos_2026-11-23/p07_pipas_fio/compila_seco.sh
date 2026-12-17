#!/bin/bash
# P07 (25/11): compilação A SECO, sem abrir o Unity, com o Roslyn do próprio editor (6000.3.25f1).
#   bash compila_seco.sh rs <arquivo.cs>      → script do rs.sh (editor): compila contra Assembly-CSharp(-Editor) já compilados
#   SUBST=<pasta> bash compila_seco.sh jogo  (os .cs da pasta substituem os de mesmo nome e os novos entram)
#   bash compila_seco.sh jogo                 → recompila TODO o Assembly-CSharp (Assets, fora de pastas Editor) do disco, contra os
#                                               outros assemblies do Library/ScriptAssemblies (Genies, pacotes) e o UnityEngine
# Imprime "0 erros" ou os erros CS. Não grava nada em Assets nem no Library (saída em pasta temporária).
U="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"; PJ="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; SA="$PJ/Library/ScriptAssemblies"
OUT="${TMP:-/tmp}/compila_seco_$$"; mkdir -p "$OUT"; RSP="$OUT/args.rsp"
w() { cygpath -w "$1" 2>/dev/null || echo "$1"; }
{
  echo "-nologo"; echo "-target:library"; echo "-nowarn:CS0618,CS0649,CS0169,CS0414,CS0219,CS0162,CS0168,CS0067,CS0108,CS0114"
  echo "-langversion:9.0"; echo "-unsafe"; echo "-nostdlib"; echo "-define:UNITY_EDITOR;UNITY_6000_3_OR_NEWER;UNITY_STANDALONE_WIN;UNITY_2021_3_OR_NEWER;UNITY_2022_3_OR_NEWER;UNITY_2023_1_OR_NEWER;ENABLE_INPUT_SYSTEM"
  echo "-r:\"$(w "$U/NetStandard/ref/2.1.0/netstandard.dll")\""
  for d in "$U/Managed/UnityEngine/"*.dll; do echo "-r:\"$(w "$d")\""; done
  for d in "$U/NetStandard/compat/2.1.0/shims/netfx/"*.dll; do [ -e "$d" ] && echo "-r:\"$(w "$d")\""; done
} > "$RSP"
if [ "$1" = rs ]; then
  for d in "$SA/"*.dll; do echo "-r:\"$(w "$d")\""; done >> "$RSP"
  sed 's/@ARG@/x|1/' "$2" > "$OUT/rs_teste.cs"
  echo "-out:\"$(w "$OUT/rs_teste.dll")\"" >> "$RSP"; echo "\"$(w "$OUT/rs_teste.cs")\"" >> "$RSP"
else
  for d in "$SA/"*.dll; do case "$(basename "$d")" in Assembly-CSharp.dll|Assembly-CSharp-Editor*.dll|*Editor*) ;; *) echo "-r:\"$(w "$d")\"";; esac; done >> "$RSP"
  for d in "$PJ"/Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll; do [ -e "$d" ] && echo "-r:\"$(w "$d")\""; done >> "$RSP"
  echo "-out:\"$(w "$OUT/Assembly-CSharp.dll")\"" >> "$RSP"
  find "$PJ/Assets" -name "*.cs" -not -path "*/Editor/*" -not -path "*/Plugins/*/Editor/*" | while read -r f; do
    a=$(dirname "$f"); skip=0; while [ "$a" != "$PJ" ] && [ "$a" != "/" ]; do ls "$a"/*.asmdef >/dev/null 2>&1 && { skip=1; break; }; a=$(dirname "$a"); done
    [ $skip = 0 ] || continue
    if [ -n "$SUBST" ] && [ -e "$SUBST/$(basename "$f")" ]; then echo "\"$(w "$SUBST/$(basename "$f")")\""; else echo "\"$(w "$f")\""; fi; done >> "$RSP"
  if [ -n "$SUBST" ]; then for n in "$SUBST"/*.cs; do find "$PJ/Assets" -name "$(basename "$n")" | grep -q . || echo "\"$(w "$n")\"" >> "$RSP"; done; fi
fi
"$U/NetCoreRuntime/dotnet.exe" "$(w "$U/DotNetSdkRoslyn/csc.dll")" "@$(w "$RSP")" 2>&1 | tee "$OUT/saida.txt" | grep -aE "error CS" | LC_ALL=C sort -u | head -40 > "$OUT/erros.txt"
n=$(grep -ac "error CS" "$OUT/erros.txt"); cat "$OUT/erros.txt"; echo "$n erros"
