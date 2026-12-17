using UnityEditor; public static class Script { public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "em Play/compilando: nada feito";
    var r = new System.Text.StringBuilder();
    foreach (var p in new[] { "Assets/PipaVerse/Scripts/Demo/CapaTecido.cs", "Assets/PipaVerse/Resources/Visuals/capa_tecido.fbx",
                              "Assets/PipaVerse/Cenario/blender_revisao/capa_tecido.blend", "Assets/PipaVerse/Cenario/blender_revisao/capa_tecido.blend1" })
        r.Append(p.Substring(p.LastIndexOf('/') + 1)).Append('=').Append(AssetDatabase.DeleteAsset(p)).Append(' ');
    AssetDatabase.Refresh(); return r.ToString();
} }
