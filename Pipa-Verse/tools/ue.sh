#!/bin/bash
# ue.sh arquivo.cs [timeout]  -> executa C# no editor aberto (Unity CLI eval_file)
F="$1"; T="${2:-120}"
[[ "$F" != /* && "$F" != C:* ]] && F="D:/Pipa Verse/Pipa-Verse/tools/ue/$F"
"$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command eval_file --file "$F" --project-path "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" --timeout "$T" 2>&1
