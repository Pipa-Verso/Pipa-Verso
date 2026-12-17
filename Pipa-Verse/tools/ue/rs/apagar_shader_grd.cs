// 20/10/2026: apaga a cópia do shader do glTF com DOTS (não deu ganho; materiais já voltaram ao original)
public static class Script { public static string Run() { bool ok = UnityEditor.AssetDatabase.DeleteAsset("Assets/PipaVerse/Shaders/glTF_GRD"); return "apagado=" + ok; } }
