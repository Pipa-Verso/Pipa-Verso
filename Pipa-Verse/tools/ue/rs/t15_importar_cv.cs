using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: nada feito";
    AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/pose_t15_cortar_varetas.json", ImportAssetOptions.ForceUpdate);
    AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/t15_cortar_varetas_objetos.json", ImportAssetOptions.ForceUpdate);
    var t = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Assets/PipaVerse/Resources/pose_t15_cortar_varetas.json");
    return "importado " + (t != null ? t.text.Length : -1);
} }
