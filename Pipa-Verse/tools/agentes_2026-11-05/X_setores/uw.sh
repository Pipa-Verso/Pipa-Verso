#!/bin/bash
# agente X: eval / run_script no editor da CÓPIA PipaVerse-Web (nunca o principal)
# uw.sh e arquivo.cs [timeout]   |  uw.sh r arquivo.cs [timeout_s]
M="$1"; F="$2"; T="${3:-60}"
P="D:/Pipa Verse/PipaVerse-Web"
if [ "$M" = e ]; then
  "$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command eval_file --file "$F" --project-path "$P" --timeout "$T" 2>&1
else
  "$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command run_script --file "$F" --entry "Script.Run" --timeout_ms $((T*1000)) --references '["UnityEngine.ImageConversionModule","UnityEngine.PhysicsModule","Unity.Collections","Unity.RenderPipelines.Universal.Runtime","Newtonsoft.Json","Unity.AI.Navigation"]' --project-path "$P" --timeout $((T+20)) 2>&1
fi
