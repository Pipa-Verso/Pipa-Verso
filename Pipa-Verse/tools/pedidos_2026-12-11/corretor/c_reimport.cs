using UnityEditor;
public static class Script { public static string Run() { foreach (var L in new[]{"0","1","2"}) AssetDatabase.ImportAsset("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q2_4_LOD" + L + "_2026-12-11.asset", ImportAssetOptions.ForceUpdate); return "ok"; } }
