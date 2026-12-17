using UnityEditor;
public static class Script { public static string Run() { AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/Mundo/CicloDiaNoite.cs", ImportAssetOptions.ForceUpdate); AssetDatabase.Refresh(); return "ok compilando=" + EditorApplication.isCompiling; } }
