#!/bin/bash
# pp_rs.sh <arquivo.cs na pasta PP_quarto> [timeout_s] [projeto: principal|web]
F="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/PP_quarto/$1"; T="${2:-300}"; P="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
[ "$3" = "web" ] && P="D:/Pipa Verse/PipaVerse-Web"
"$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command run_script --file "$F" --entry "Script.Run" --timeout_ms $((T*1000)) --references '["UnityEngine.ImageConversionModule","UnityEngine.PhysicsModule","Unity.Collections","Unity.RenderPipelines.Universal.Runtime","Unity.RenderPipelines.Core.Runtime","Newtonsoft.Json","Unity.AI.Navigation","UnityEngine.AudioModule","UnityEngine.UI"]' --project-path "$P" --timeout $((T+20)) 2>&1 | grep -o '"success":[a-z]*,"result":.*\|"error":.*' | head -c 3000; echo
