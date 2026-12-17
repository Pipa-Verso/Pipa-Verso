using UnityEditor; public static class Script { public static string Run() {
    var t = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp");
    var f = t?.GetMethod("CachorroAlcanca", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} icone={(f != null ? "existe" : "ainda não")}";
} }
