#!/bin/bash
# Checagem de compilação do trânsito v2 (NÃO toca no projeto nem no Unity).
# Compila TODOS os .cs de PipaVerse-Unity63/Assets/PipaVerse/Scripts, trocando os que existem no staging
# (tools/gta4/transito_v2/Assets/PipaVerse/Scripts/...) pela versão nova e somando os arquivos novos do staging,
# contra os DLLs de Library/ScriptAssemblies (menos Assembly-CSharp*), UnityEngine/UnityEditor (módulos), netstandard,
# mscorlib e Newtonsoft. Uso: bash compilar_v2.sh [original]   ("original" = sem o staging, para comparar)
D="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"
P="/d/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
B="$(cd "$(dirname "$0")" && pwd)"
S="$B/Assets/PipaVerse/Scripts"
OUT="${TMP:-/tmp}/sinalizacao_check"; mkdir -p "$OUT"; RSP="$OUT/r.rsp"; LST="$OUT/lista.txt"
DEF="GENIES_SDK;TOOLBOX_FORCE_DEFAULT_LISTS;UNITY_POST_PROCESSING_STACK_V2;GENIES_PACOTE;UNITY_EDITOR;UNITY_STANDALONE_WIN;UNITY_STANDALONE;UNITY_6000_0_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2021_1_OR_NEWER"
: > "$LST"
echo "$D/NetStandard/ref/2.1.0/netstandard.dll" >> "$LST"
echo "$D/NetStandard/compat/2.1.0/shims/netfx/mscorlib.dll" >> "$LST"
for f in "$D"/Managed/UnityEngine/*.dll; do echo "$f" >> "$LST"; done
for f in "$P"/Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll; do echo "$f" >> "$LST"; done
for f in "$P"/Library/ScriptAssemblies/*.dll; do case "$(basename "$f")" in Assembly-CSharp*) ;; *) echo "$f" >> "$LST";; esac; done
NREF=$(wc -l < "$LST")
find "$P/Assets/PipaVerse/Scripts" -name '*.cs' | while read f; do
  rel="${f#$P/Assets/PipaVerse/Scripts/}"
  if [ "$1" != "original" ] && [ -f "$S/$rel" ]; then echo "$S/$rel"; else echo "$f"; fi
done >> "$LST"
if [ "$1" != "original" ]; then
  find "$S" -name '*.cs' | while read f; do rel="${f#$S/}"; [ -f "$P/Assets/PipaVerse/Scripts/$rel" ] || echo "$f"; done >> "$LST"
fi
{
 echo "-nologo -target:library -nowarn:0649,0414,0169,0618,0162,0168,0219 -langversion:9 -nostdlib -unsafe -define:$DEF -out:\"$(cygpath -w "$OUT/check.dll")\""
 cygpath -w -f "$LST" | awk -v n="$NREF" '{ if (NR <= n) print "-r:\"" $0 "\""; else print "\"" $0 "\"" }'
} > "$RSP"
"$D/NetCoreRuntime/dotnet.exe" "$D/DotNetSdkRoslyn/csc.dll" "@$(cygpath -w "$RSP")" 2>&1 | tr -d '\r' | grep -a -v "warning CS" > "$OUT/saida.txt"
echo "arquivos .cs: $(( $(wc -l < "$LST") - NREF ))  erros: $(grep -a -c 'error CS' "$OUT/saida.txt")"
grep -a 'error CS' "$OUT/saida.txt" | head -60
