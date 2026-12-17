#!/bin/bash
# tc.sh ARG -> teste do caderno (teste_caderno.cs) no Play, com o Input System nas referências
sed "s#@ARG@#$1#" ue/rs/teste_caderno.cs > ue/rs/teste_caderno_tmp.cs
"$LOCALAPPDATA/Unity/bin/unity.exe" --no-banner command run_script --file "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/teste_caderno_tmp.cs" --entry "Script.Run" --timeout_ms 60000 --references '["Unity.InputSystem","UnityEngine.UI","Newtonsoft.Json"]' --project-path "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63" --timeout 80 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"message":"[^"]*"' | grep -v Unreachable | head -3
