using UnityEditor;
public static class Script { public static string Run() { bool ok = AssetDatabase.DeleteAsset("Assets/PipaVerse/Temp_T32cmp"); return "apagado=" + ok + " existe=" + AssetDatabase.IsValidFolder("Assets/PipaVerse/Temp_T32cmp"); } }
