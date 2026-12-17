#!/bin/bash
# rs.sh arquivo.cs [timeout_s] -> compila e roda Script.Run() no editor (sem o limite de 5 s do eval)  (cópia PipaVerse-Web, agente C setores 04/11)
F="$1"; T="${2:-300}"
[[ "$F" != /* && "$F" != C:* ]] && F="D:/Pipa Verse/Pipa-Verse/tools/ue/rs_web/$F"
"$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command run_script --file "$F" --entry "Script.Run" --timeout_ms $((T*1000)) --references '["UnityEngine.ImageConversionModule","UnityEngine.PhysicsModule","Unity.Collections","Unity.RenderPipelines.Universal.Runtime","Newtonsoft.Json","Unity.AI.Navigation"]' --project-path "D:/Pipa Verse/PipaVerse-Web" --timeout $((T+20)) 2>&1
