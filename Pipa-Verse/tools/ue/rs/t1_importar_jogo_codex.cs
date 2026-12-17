using UnityEditor;
public static class Script { public static string Run(){ AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/Jogo.cs", ImportAssetOptions.ForceUpdate); return "ImportAsset(Jogo.cs) solicitado; verificar recompilação e timestamp antes do teste"; } }
