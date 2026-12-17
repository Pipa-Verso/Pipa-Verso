using UnityEngine; using UnityEditor;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        bool ok = EditorApplication.ExecuteMenuItem("Pipa Verse/Animações/Importar clipes Genies do Blender");
        var sb = new System.Text.StringBuilder("menu=" + ok + "; ");
        foreach (var n in new[] { "boiar", "nadar" }) {
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/PipaVerse/Resources/AnimacoesJogadorGenies/" + n + ".anim");
            sb.Append(c == null ? n + " NAO ACHADO; " : $"{n}: {c.length:F2}s loop={c.isLooping} humano={c.isHumanMotion}; ");
        }
        return sb.ToString();
    }
}
