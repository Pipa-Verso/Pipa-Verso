#!/bin/bash
# P09: compila A SECO os scripts de editor do P09 (tools/ue/rs/p09_*.cs) contra o Assembly-CSharp da compilação a seco
# (rode antes: python -I compilar_seco.py). Não toca no Unity nem no Assets.
P="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"; D="$(python -I -c 'import tempfile;print(tempfile.gettempdir().replace(chr(92),"/"))')/p09_compilar_seco"
U="/c/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Data"; E="$P/Library/Bee/artifacts/1900b0aE.dag/Assembly-CSharp-Editor.rsp"
[ -f "$D/Assembly-CSharp.dll" ] || { echo "rode antes: python -I compilar_seco.py"; exit 1; }
cd "$P"
grep -E '^-r:|^-reference|^-define|^-langversion|^-nowarn|^-nullable|^-unsafe' "$E" | grep -v 'Assembly-CSharp.dll"' > "$D/rs_base.rsp"
echo "-r:\"$D/Assembly-CSharp.dll\"" >> "$D/rs_base.rsp"; echo '-r:"Library/ScriptAssemblies/Assembly-CSharp-Editor.dll"' >> "$D/rs_base.rsp"
for f in p09_censo p09_nav_vila p09_pontos_bichos p09_play_leve; do
  sed "s#@ARG@#TrafegoCidade#" "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/$f.cs" > "$D/$f.cs"
  n=$("$U/NetCoreRuntime/dotnet.exe" exec "$U/DotNetSdkRoslyn/csc.dll" -nostdlib -noconfig -target:library -out:"$D/$f.dll" @"$D/rs_base.rsp" "$D/$f.cs" 2>&1 | grep -c "error")
  echo "$f: erros $n, dll $([ -f "$D/$f.dll" ] && echo sim || echo NÃO)"
done
