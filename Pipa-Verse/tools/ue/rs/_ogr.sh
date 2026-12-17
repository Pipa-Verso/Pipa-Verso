#!/bin/bash
# _ogr.sh ARG [timeout] -> roda otimiza_glb_resources.cs com o ARG
A="$1"; T="${2:-300}"; D="D:/Pipa Verse/Pipa-Verse/tools/ue/rs"
sed "s/@ARG@/$A/" "$D/otimiza_glb_resources.cs" > "$D/_ogr_tmp.cs"
"$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command run_script --file "$D/_ogr_tmp.cs" --entry "Script.Run" --timeout_ms $((T*1000)) --references '["UnityEngine.ImageConversionModule","UnityEngine.PhysicsModule","Unity.Collections","Unity.RenderPipelines.Universal.Runtime","Whinarn.UnityMeshSimplifier.Runtime"]' --project-path "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" --timeout $((T+20)) 2>&1
