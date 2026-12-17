#!/bin/bash
# rs_in.sh: igual ao rs.sh, com o Unity.InputSystem nas referências (a9, 12/11)
F="$1"; T="${2:-300}"
[[ "$F" != /* && "$F" != C:* ]] && F="D:/Pipa Verse/Pipa-Verse/tools/ue/rs/$F"
"$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command run_script --file "$F" --entry "Script.Run" --timeout_ms $((T*1000)) --references '["UnityEngine.ImageConversionModule","UnityEngine.PhysicsModule","Unity.Collections","Unity.RenderPipelines.Universal.Runtime","Newtonsoft.Json","Unity.AI.Navigation","Unity.InputSystem"]' --project-path "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" --timeout $((T+20)) 2>&1
